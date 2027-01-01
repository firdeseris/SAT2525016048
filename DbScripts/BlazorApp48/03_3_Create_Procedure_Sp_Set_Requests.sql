USE BlazorApp48
go

-- Ekleme, güncelleme ve silme yordamını oluştur veya değiştir
create or alter procedure Municipality.Sp_Set_Requests
    -- İşlenecek verileri JSON biçiminde al
    @Values nvarchar(max) = '[]'
as
begin
    -- Etkilenen satır sayısı iletilerini kapat
    set nocount on

    -- Çalışma zamanı hatalarında işlemi geri almayı etkinleştir
    set xact_abort on

    -- İşlem sonuçları için tablo değişkeni tanımla
    declare @result table
    (
        -- İşlem türünü ekleme için 1, güncelleme için 0 ve silme için -1 olarak kullan
        OperationType int,
        AffectedCount int not null,
        Message nvarchar(max) not null
    )

    -- Hata denetimli işlem bloğunu başlat
    begin try
        -- Veri değişikliği işlemini başlat
        begin transaction

        -- Gelen verinin JSON dizisi olduğunu doğrula
        if @Values is null or isjson(@Values) <> 1
            or left(ltrim(@Values), 1) <> '['
        begin
            ;throw 50001, N'Values bir JSON dizisi olmalıdır.', 1;
        end

        -- Gelen veriler için geçici tablo değişkeni tanımla
        declare @temp table
        (
            OperationType int null,
            Id int null,
            Title nvarchar(120) null,
            Description nvarchar(2000) null,
            Status tinyint null,
            ServiceUnitId int null,
            ImagePath nvarchar(1024) null,
            HasImagePath bit not null
        )

        -- JSON alanlarını geçici tablo değişkenine aktar
        insert into @temp (OperationType, Id, Title, Description, Status, ServiceUnitId, ImagePath, HasImagePath)
        select parsed.OperationType,
            parsed.Id,
            parsed.Title,
            parsed.Description,
            parsed.Status,
            parsed.ServiceUnitId,
            parsed.ImagePath,
            case when exists
                (select 1 from openjson(items.value) imageProperty where imageProperty.[key] = N'ImagePath')
                then 1 else 0 end
        from openjson(@Values) items
        cross apply openjson(items.value)
        with
        (
            OperationType int '$.OperationType',
            Id int '$.Id',
            Title nvarchar(120) '$.Title',
            Description nvarchar(2000) '$.Description',
            Status tinyint '$.Status',
            ServiceUnitId int '$.ServiceUnitId',
            ImagePath nvarchar(1024) '$.ImagePath'
        ) parsed

        -- Etkilenen kayıt sayısı için değişken tanımla
        declare @affected int

        -- Yeni kayıtları ekle
        insert into Municipality.ServiceRequest (Title, Description, Status, ServiceUnitId, ImagePath, CreatedDateTime)
        select t.Title, t.Description, coalesce(t.Status, 0), t.ServiceUnitId,
            case when t.HasImagePath = 1 then nullif(t.ImagePath, N'') else null end,
            sysutcdatetime()
        from @temp t
        where t.OperationType = 1

        -- Ekleme sonucunu kaydet
        set @affected = @@rowcount
        insert into @result (OperationType, AffectedCount, Message)
        values (1, @affected, N'insert')

        -- Mevcut kayıtları güncelle
        update s
        set s.Title = t.Title,
            s.Description = t.Description,
            s.Status = coalesce(t.Status, 0),
            s.ServiceUnitId = t.ServiceUnitId,
            s.ImagePath = case
                when t.HasImagePath = 1 and t.ImagePath = N'' then s.ImagePath
                when t.HasImagePath = 1 then t.ImagePath
                else s.ImagePath
            end
        from @temp t
            join Municipality.ServiceRequest s on s.Id = t.Id
        where t.OperationType = 0

        -- Güncelleme sonucunu kaydet
        set @affected = @@rowcount
        insert into @result (OperationType, AffectedCount, Message)
        values (0, @affected, N'update')

        -- Mevcut kayıtları sil
        delete s
        from @temp t
            join Municipality.ServiceRequest s on s.Id = t.Id
        where t.OperationType = -1

        -- Silme sonucunu kaydet
        set @affected = @@rowcount
        insert into @result (OperationType, AffectedCount, Message)
        values (-1, @affected, N'delete')

        -- Veri değişikliklerini onayla
        commit transaction
    end try
    -- Yakalanan hatayı işle
    begin catch
        -- Açık işlem varsa veri değişikliklerini geri al
        if xact_state() <> 0
            rollback transaction

        -- Hata durumunda işlem sonuçlarını temizle
        delete from @result

        -- Hata bilgilerini işlem sonuçlarına ekle
        insert into @result (OperationType, AffectedCount, Message)
        select op.OperationType, -error_number(), error_message()
        from (values (1), (0), (-1)) op(OperationType)
    end catch

    -- İşlem sonuçlarını döndür
    select OperationType, AffectedCount, Message
    from @result
    order by OperationType

end
go

-- Konuya uygun örnek veriler 09_1_Seed_Municipality_Sample_Data.sql dosyasındadır.
