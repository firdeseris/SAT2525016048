using Entities;

using Enums;

using FieldDefinitions;

using Helpers;

using Microsoft.AspNetCore.Components;

using Modals;
 
namespace BlazorApp00.Components.XComponents;
 
// Modal form sonucu önce tablo modeline hazırlanır; veritabanı kaydı sayfanın Kaydet işlemindedir.

public static class XFormModal

{

    public static async Task ShowAsync<TItem>(

        object receiver,

        ModalService modal,

        XFormHelper<TItem> form,

        IReadOnlyList<FieldDefinition> fields,

        Operation operation,

        TItem? item = null,

        bool isBusy = false,

        string title = "Kayıt işlemi")

        where TItem : class, IBaseEntity, new()

    {

        if (isBusy || form.Row is not null) return;

        form.Open(operation, item);

        if (form.Row is not { } row) return;
 
        try

        {

            var result = await modal.Show<XForm<TItem>>(

                new ModalOptions { Title = title, ShowFooter = false },

                new()

                {

                    [nameof(XForm<TItem>.Item)] = row.Item,

                    [nameof(XForm<TItem>.Fields)] = fields,

                    [nameof(XForm<TItem>.Operation)] = operation,

                    [nameof(XForm<TItem>.IsBusy)] = isBusy,

                    [nameof(XForm<TItem>.OnSave)] = EventCallback.Factory.Create<TItem>(

                        receiver, entity => modal.Close(true, entity)),

                    [nameof(XForm<TItem>.OnClose)] = EventCallback.Factory.Create(

                        receiver, () => modal.Close())

                });

            if (result.Confirmed && result.Value is TItem entity)

                form.Save(entity);

        }

        finally

        {

            form.Close();

        }

    }

}

 