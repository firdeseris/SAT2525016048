using Attributes;

namespace Enums;

public enum UIAction
{
    [Color("success"), LocalizationAttribute("ActionNew", "Yeni"), Symbol("➕")]
    New,

    [Color("secondary"), LocalizationAttribute("Cancel", "İptal"), Symbol("❌")]
    Cancel,

    [Color("primary"), LocalizationAttribute("Save", "Kaydet"), Symbol("💾")]
    Save,

    [Color("info"), LocalizationAttribute("List", "Liste"), Symbol("📋")]
    List,

    [Color("primary"), LocalizationAttribute("Filter", "Filtrele"), Symbol("🔍")]
    Filter,

    [LocalizationAttribute("SelectAll", "Tümünü seç"), Symbol("☑")]
    SelectAll,

    [LocalizationAttribute("ClearSelection", "Seçimi kaldır"), Symbol("☐")]
    ClearSelection,

    [LocalizationAttribute("InvertSelection", "Seçimi ters çevir"), Symbol("⇄")]
    InvertSelection,

    [Color("secondary"), LocalizationAttribute("Close", "Kapat"), Symbol("✖")]
    Close
}
