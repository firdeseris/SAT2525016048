USE BlazorApp00;
GO

set nocount on;

if has_perms_by_name(db_name(), N'DATABASE', N'VIEW DEFINITION') = 0
    print N'Bilgi: VIEW DEFINITION yetkisi olmadığında yalnızca görülebilen nesneler listelenir.';

-- Tablo, görünüm ve kullanıcı tanımlı tablo türlerinin gerçek adları.
declare @Containers table
(
    ObjectId int primary key,
    SchemaName sysname,
    ObjectName sysname,
    ObjectKind varchar(2),
    CreatedDate datetime,
    ModifiedDate datetime
);

insert into @Containers
select object_id, schema_name(schema_id), name, 'U', create_date, modify_date
from sys.tables
where is_ms_shipped = 0 and name <> N'__EFMigrationsHistory'
union all
select object_id, schema_name(schema_id), name, 'V', create_date, modify_date
from sys.views where is_ms_shipped = 0
union all
select tt.type_table_object_id, schema_name(tt.schema_id), tt.name, 'TT', o.create_date, o.modify_date
from sys.table_types tt
join sys.objects o on o.object_id = tt.type_table_object_id
where tt.is_user_defined = 1;

-- Veri tipi yazımı tek yerde hazırlanır: nvarchar(100), decimal(18, 2),
-- datetime2(7), varbinary(max), Şema.KullanıcıTürü, typed XML vb.
declare @TypeText table
(
    SourceKind char(1), ObjectId int, ItemId int,
    TypeName nvarchar(max),
    primary key (SourceKind, ObjectId, ItemId)
);

;with TypeUsages as
(
    select 'C' SourceKind, c.object_id ObjectId, c.column_id ItemId,
        c.user_type_id UserTypeId, c.max_length MaxLength,
        c.precision PrecisionValue, c.scale ScaleValue,
        c.xml_collection_id XmlCollectionId, c.is_xml_document IsXmlDocument,
        cast(0 as bit) IsCursor
    from sys.columns c
    where exists (select 1 from @Containers x where x.ObjectId = c.object_id)
       or exists (select 1 from sys.objects o where o.object_id = c.object_id
                  and o.is_ms_shipped = 0 and o.type in ('IF', 'TF', 'FT'))
    union all
    select 'P', p.object_id, p.parameter_id, p.user_type_id, p.max_length,
        p.precision, p.scale, p.xml_collection_id, p.is_xml_document, p.is_cursor_ref
    from sys.parameters p
    join sys.objects o on o.object_id = p.object_id and o.is_ms_shipped = 0
    union all
    select 'T', t.user_type_id, 0, t.system_type_id, t.max_length,
        t.precision, t.scale, 0, 0, 0
    from sys.types t
    where t.is_user_defined = 1 and t.is_table_type = 0 and t.is_assembly_type = 0
    union all
    select 'S', s.object_id, 0, s.user_type_id, cast(0 as smallint),
        s.precision, s.scale, 0, 0, 0
    from sys.sequences s where s.is_ms_shipped = 0
)
insert into @TypeText
select u.SourceKind, u.ObjectId, u.ItemId,
    cast(case
        when u.IsCursor = 1 then N'cursor'
        when t.is_user_defined = 1 or t.is_assembly_type = 1 or t.is_table_type = 1
            then schema_name(t.schema_id) + N'.' + t.name
        else t.name + case
            when t.name in (N'nvarchar', N'nchar') then
                N'(' + case when u.MaxLength = -1 then N'max'
                    else convert(nvarchar(10), u.MaxLength / 2) end + N')'
            when t.name in (N'varchar', N'char', N'varbinary', N'binary') then
                N'(' + case when u.MaxLength = -1 then N'max'
                    else convert(nvarchar(10), u.MaxLength) end + N')'
            when t.name in (N'decimal', N'numeric') then
                N'(' + convert(nvarchar(10), u.PrecisionValue) + N', '
                     + convert(nvarchar(10), u.ScaleValue) + N')'
            when t.name in (N'datetime2', N'datetimeoffset', N'time') then
                N'(' + convert(nvarchar(10), u.ScaleValue) + N')'
            when t.name = N'float' then
                N'(' + convert(nvarchar(10), u.PrecisionValue) + N')'
            when t.name = N'xml' and u.XmlCollectionId <> 0 then
                N'(' + case when u.IsXmlDocument = 1 then N'DOCUMENT ' else N'CONTENT ' end
                + schema_name(x.schema_id) + N'.' + x.name + N')'
            else N'' end
        end as nvarchar(max))
from TypeUsages u
left join sys.types t on t.user_type_id = u.UserTypeId
left join sys.xml_schema_collections x on x.xml_collection_id = u.XmlCollectionId;

declare @ColumnLists table (ObjectId int primary key, ColumnsText nvarchar(max));
insert into @ColumnLists
select t.ObjectId,
    string_agg(cast(c.name + N' (' + t.TypeName + N')' as nvarchar(max)), N', ')
        within group (order by c.column_id)
from @TypeText t
join sys.columns c on c.object_id = t.ObjectId and c.column_id = t.ItemId
where t.SourceKind = 'C'
group by t.ObjectId;

declare @ParameterLists table (ObjectId int primary key, ParametersText nvarchar(max));
insert into @ParameterLists
select t.ObjectId,
    string_agg(cast(p.name + N' (' + t.TypeName + N')'
        + case when p.is_cursor_ref = 1 then N' VARYING' else N'' end
        + case when p.is_output = 1 then N' OUTPUT' else N'' end
        + case when p.is_readonly = 1 then N' READONLY' else N'' end as nvarchar(max)), N', ')
        within group (order by p.parameter_id)
from @TypeText t
join sys.parameters p on p.object_id = t.ObjectId and p.parameter_id = t.ItemId
where t.SourceKind = 'P' and p.parameter_id > 0
group by t.ObjectId;

-- 01 Tables
select x.SchemaName as schema_name,
    x.ObjectName as table_name, c.ColumnsText as columns,
    x.CreatedDate as created_datetime, x.ModifiedDate as modified_datetime
from @Containers x
left join @ColumnLists c on c.ObjectId = x.ObjectId
where x.ObjectKind = 'U'
order by x.SchemaName, x.ObjectName;

-- 02 PKs: anahtar sütunları kendi sıralarıyla bir arada gösterilir.
select k.name as primary_key_name, x.SchemaName as schema_name,
    x.ObjectName as table_name, cols.ColumnsText as columns,
    k.create_date as created_datetime, k.modify_date as modified_datetime
from sys.key_constraints k
join @Containers x on x.ObjectId = k.parent_object_id
outer apply
(
    select string_agg(cast(c.name as nvarchar(max)), N', ')
        within group (order by ic.key_ordinal) as ColumnsText
    from sys.index_columns ic
    join sys.columns c on c.object_id = ic.object_id and c.column_id = ic.column_id
    where ic.object_id = k.parent_object_id and ic.index_id = k.unique_index_id
        and ic.key_ordinal > 0
) cols
where k.type = 'PK'
order by x.SchemaName, x.ObjectName, k.name;

-- sys.indexes ayrı oluşturulma/değiştirilme tarihi tutmaz; tablo tarihleri indeks tarihi olarak gösterilmez.
-- İndeksler bir kez hazırlanır; tablolar ve görünümler ayrı listelenir.
declare @IndexLists table
(
    ObjectId int, IndexName sysname, ColumnsText nvarchar(max),
    IncludedColumnsText nvarchar(max), IndexType nvarchar(60),
    IsUnique bit, IndexSource nvarchar(20), FilterText nvarchar(max), IsEnabled bit
);
insert into @IndexLists
select i.object_id, i.name, cols.ColumnsText, inc.ColumnsText, i.type_desc,
    i.is_unique,
    case when i.is_primary_key = 1 then N'PRIMARY KEY'
         when i.is_unique_constraint = 1 then N'UNIQUE' else N'INDEX' end,
    i.filter_definition, cast(1 - i.is_disabled as bit)
from sys.indexes i
join @Containers x on x.ObjectId = i.object_id
outer apply
(
    select string_agg(cast(c.name
        + case when ix.type in (1, 2) and ic.key_ordinal > 0
            then case when ic.is_descending_key = 1 then N' DESC' else N' ASC' end
            else N'' end as nvarchar(max)), N', ')
        within group (order by case when ic.key_ordinal > 0
            then ic.key_ordinal else ic.index_column_id end, ic.index_column_id) as ColumnsText
    from sys.index_columns ic
    join sys.indexes ix on ix.object_id = ic.object_id and ix.index_id = ic.index_id
    join sys.columns c on c.object_id = ic.object_id and c.column_id = ic.column_id
    where ic.object_id = i.object_id and ic.index_id = i.index_id
        and (ic.key_ordinal > 0 or i.type not in (1, 2, 7))
) cols
outer apply
(
    select string_agg(cast(c.name as nvarchar(max)), N', ')
        within group (order by ic.index_column_id) as ColumnsText
    from sys.index_columns ic
    join sys.columns c on c.object_id = ic.object_id and c.column_id = ic.column_id
    where ic.object_id = i.object_id and ic.index_id = i.index_id
        and ic.is_included_column = 1 and i.type not in (5, 6)
) inc
where i.index_id > 0 and i.is_hypothetical = 0 and i.is_primary_key = 0;

-- 03 Indexes: index_type CLUSTERED / NONCLUSTERED / COLUMNSTORE / HASH vb. gösterir.
select i.IndexName as index_name, x.SchemaName as schema_name,
    x.ObjectName as table_name, i.ColumnsText as columns,
    i.IncludedColumnsText as included_columns, i.IndexType as index_type,
    i.IsUnique as is_unique, i.FilterText as filter_definition
from @IndexLists i
join @Containers x on x.ObjectId = i.ObjectId
where x.ObjectKind in ('U', 'TT')
order by x.SchemaName, x.ObjectName, i.IndexName;

-- 04 FKs: iki sütun listesi aynı sıradadır; bileşik eşleşmeler korunur.
select f.name as foreign_key_name, x.SchemaName as schema_name,
    x.ObjectName as table_name, cols.ColumnsText as columns,
    schema_name(r.schema_id) as referenced_schema_name, r.name as referenced_table_name,
    cols.ReferenceColumnsText as referenced_columns,
    f.delete_referential_action_desc as on_delete,
    f.create_date as created_datetime, f.modify_date as modified_datetime
from sys.foreign_keys f
join @Containers x on x.ObjectId = f.parent_object_id
join sys.tables r on r.object_id = f.referenced_object_id
outer apply
(
    select string_agg(cast(pc.name as nvarchar(max)), N', ')
            within group (order by fc.constraint_column_id) as ColumnsText,
        string_agg(cast(rc.name as nvarchar(max)), N', ')
            within group (order by fc.constraint_column_id) as ReferenceColumnsText
    from sys.foreign_key_columns fc
    join sys.columns pc on pc.object_id = fc.parent_object_id and pc.column_id = fc.parent_column_id
    join sys.columns rc on rc.object_id = fc.referenced_object_id and rc.column_id = fc.referenced_column_id
    where fc.constraint_object_id = f.object_id
) cols
where r.name <> N'__EFMigrationsHistory'
order by x.SchemaName, x.ObjectName, f.name;

-- 05 Triggers: tablo ve görünüm üzerindeki DML trigger'lar.
select tr.name as trigger_name, schema_name(o.schema_id) as schema_name,
    x.ObjectName as parent_name,
    ev.EventsText as events,
    case when tr.is_instead_of_trigger = 1 then N'INSTEAD OF' else N'AFTER' end as timing,
    cast(1 - tr.is_disabled as bit) as is_enabled,
    tr.create_date as created_datetime, tr.modify_date as modified_datetime
from sys.triggers tr
join sys.objects o on o.object_id = tr.object_id
join @Containers x on x.ObjectId = tr.parent_id
outer apply
(
    select string_agg(cast(e.type_desc as nvarchar(max)), N', ')
        within group (order by case e.type_desc
            when N'INSERT' then 1 when N'UPDATE' then 2 when N'DELETE' then 3 else 4 end, e.type_desc) as EventsText
    from sys.trigger_events e where e.object_id = tr.object_id
) ev
where tr.parent_class = 1 and tr.is_ms_shipped = 0
order by schema_name(o.schema_id), x.ObjectName, tr.name;

-- 06 Uniques: UNIQUE kısıtları; bağımsız unique indeksler Index listesinde yer alır.
select k.name as constraint_name, x.SchemaName as schema_name,
    x.ObjectName as table_name, cols.ColumnsText as columns,
    k.create_date as created_datetime, k.modify_date as modified_datetime
from sys.key_constraints k
join @Containers x on x.ObjectId = k.parent_object_id
outer apply
(
    select string_agg(cast(c.name as nvarchar(max)), N', ')
        within group (order by ic.key_ordinal) as ColumnsText
    from sys.index_columns ic
    join sys.columns c on c.object_id = ic.object_id and c.column_id = ic.column_id
    where ic.object_id = k.parent_object_id and ic.index_id = k.unique_index_id
        and ic.key_ordinal > 0
) cols
where k.type = 'UQ'
order by x.SchemaName, x.ObjectName, k.name;

-- 07 Views
select x.SchemaName as schema_name,
    x.ObjectName as view_name, c.ColumnsText as columns,
    x.CreatedDate as created_datetime, x.ModifiedDate as modified_datetime
from @Containers x
left join @ColumnLists c on c.ObjectId = x.ObjectId
where x.ObjectKind = 'V'
order by x.SchemaName, x.ObjectName;

-- 08 View_Indexes
select i.IndexName as index_name, x.SchemaName as schema_name,
    x.ObjectName as view_name, i.ColumnsText as columns,
    i.IncludedColumnsText as included_columns, i.IndexType as index_type,
    i.IsUnique as is_unique, i.FilterText as filter_definition
from @IndexLists i
join @Containers x on x.ObjectId = i.ObjectId
where x.ObjectKind = 'V'
order by x.SchemaName, x.ObjectName, i.IndexName;

-- 09 Types: alias, CLR ve tablo türleri.
select schema_name(t.schema_id) as schema_name, t.name as type_name,
    case when t.is_table_type = 1 then N'Table'
         when t.is_assembly_type = 1 then N'CLR' else N'Alias' end as type_kind,
    case when t.is_table_type = 1 then cols.ColumnsText
         when t.is_assembly_type = 1 then cast(a.name collate database_default
             + N' / ' + at.assembly_class collate database_default as nvarchar(max))
         else base.TypeName end as definition
from sys.types t
left join sys.table_types tt on tt.user_type_id = t.user_type_id
left join @ColumnLists cols on cols.ObjectId = tt.type_table_object_id
left join @TypeText base on base.SourceKind = 'T' and base.ObjectId = t.user_type_id and base.ItemId = 0
left join sys.assembly_types at on at.user_type_id = t.user_type_id
left join sys.assemblies a on a.assembly_id = at.assembly_id
where t.is_user_defined = 1
order by schema_name(t.schema_id), t.name;

-- 10 Procedures: parametre varsayılanları T-SQL için sys.parameters'ta tutulmaz.
select schema_name(p.schema_id) as schema_name,
    p.name as procedure_name, coalesce(pl.ParametersText, N'') as parameters,
    p.create_date as created_datetime, p.modify_date as modified_datetime
from sys.procedures p
left join @ParameterLists pl on pl.ObjectId = p.object_id
where p.is_ms_shipped = 0
order by schema_name(p.schema_id), p.name;

-- 11 Functions: scalar, inline TVF, multi-statement TVF ve CLR işlevleri.
select schema_name(o.schema_id) as schema_name,
    o.name as function_name, o.type_desc as function_type,
    coalesce(pl.ParametersText, N'') as parameters,
    case when o.type in ('IF', 'TF', 'FT')
         then N'TABLE (' + cols.ColumnsText + N')' else rt.TypeName end as return_type,
    o.create_date as created_datetime, o.modify_date as modified_datetime
from sys.objects o
left join @ParameterLists pl on pl.ObjectId = o.object_id
left join @ColumnLists cols on cols.ObjectId = o.object_id
left join @TypeText rt on rt.SourceKind = 'P' and rt.ObjectId = o.object_id and rt.ItemId = 0
where o.is_ms_shipped = 0 and o.type in ('FN', 'IF', 'TF', 'FS', 'FT', 'AF')
order by schema_name(o.schema_id), o.name;

-- 12 Checks: sütun düzeyinde sütun adı, tablo düzeyinde koşul gösterilir.
select ck.name as constraint_name, x.SchemaName as schema_name,
    x.ObjectName as table_name, c.name as column_name,
    ck.definition as check_definition, cast(1 - ck.is_disabled as bit) as is_enabled,
    cast(1 - ck.is_not_trusted as bit) as is_trusted,
    ck.create_date as created_datetime, ck.modify_date as modified_datetime
from sys.check_constraints ck
join @Containers x on x.ObjectId = ck.parent_object_id
left join sys.columns c on c.object_id = ck.parent_object_id and c.column_id = ck.parent_column_id
order by x.SchemaName, x.ObjectName, ck.name;

-- 13 Defaults
select d.name as constraint_name, x.SchemaName as schema_name,
    x.ObjectName as table_name, c.name as column_name,
    d.definition as default_definition,
    d.create_date as created_datetime, d.modify_date as modified_datetime
from sys.default_constraints d
join @Containers x on x.ObjectId = d.parent_object_id
join sys.columns c on c.object_id = d.parent_object_id and c.column_id = d.parent_column_id
order by x.SchemaName, x.ObjectName, c.column_id;

-- 14 Identity_Columns: IDENTITY bir nesne değil, sütun özelliğidir.
select x.SchemaName as schema_name,
    x.ObjectName as table_name, c.name as column_name,
    c.seed_value as start_value, c.increment_value as increment_value
from sys.identity_columns c
join @Containers x on x.ObjectId = c.object_id
order by x.SchemaName, x.ObjectName, c.column_id;

-- 15 Computed_Columns: hesaplanan sütunlar.
select x.SchemaName as schema_name,
    x.ObjectName as table_name, c.name as column_name,
    c.definition as expression, c.is_persisted as is_persisted
from sys.computed_columns c
join @Containers x on x.ObjectId = c.object_id
order by x.SchemaName, x.ObjectName, c.column_id;

-- 16 Sequences
select schema_name(s.schema_id) as schema_name,
    s.name as sequence_name, t.TypeName as data_type,
    s.start_value as start_value, s.increment as increment_value, s.is_cycling as is_cycling,
    s.create_date as created_datetime, s.modify_date as modified_datetime
from sys.sequences s
left join @TypeText t on t.SourceKind = 'S' and t.ObjectId = s.object_id and t.ItemId = 0
where s.is_ms_shipped = 0
order by schema_name(s.schema_id), s.name;

-- 17 Synonyms: hedef, farklı sunucu/veritabanını da içerebildiğinden tam adla gösterilir.
select schema_name(s.schema_id) as schema_name,
    s.name as synonym_name, s.base_object_name as base_object_name,
    s.create_date as created_datetime, s.modify_date as modified_datetime
from sys.synonyms s where s.is_ms_shipped = 0
order by schema_name(s.schema_id), s.name;

-- 18 Rules: CHECK constraint değil, eski CREATE RULE nesneleri.
select o.name as rule_name, schema_name(o.schema_id) as schema_name,
    object_definition(o.object_id) as definition,
    o.create_date as created_datetime, o.modify_date as modified_datetime
from sys.objects o
where o.is_ms_shipped = 0 and o.type = 'R' and o.parent_object_id = 0
order by schema_name(o.schema_id), o.name;
