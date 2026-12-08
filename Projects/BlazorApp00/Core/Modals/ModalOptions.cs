namespace Modals;
 
public enum ModalSize

{

    Default,

    Small,

    Large,

    XLarge

}
 
public sealed record ModalOptions

{

    public ModalType Type { get; init; }

    public ModalSize Size { get; init; } = ModalSize.Default;

    public string Title { get; init; } = "";

    public string? Message { get; init; }

    public string? Value { get; init; }

    // 0: Otomatik kapanma kapalı; pozitif değerler saniye cinsindendir.

    public int AutoCloseSeconds { get; init; } = 0;

    public string OkText { get; init; } = "Tamam";

    public string CancelText { get; init; } = "İptal";

    public bool ShowFooter { get; init; } = true;

}

 