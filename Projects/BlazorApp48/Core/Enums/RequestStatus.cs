using Attributes;

namespace Enums;

public enum RequestStatus
 
{
 
    [Color("primary"), Symbol("📥"), LocalizationAttribute("StatusReceived", "Alındı")]
 
    Received = 0,

    [Color("warning"), Symbol("🔎"), LocalizationAttribute("StatusReviewing", "İnceleniyor")]

    InReview = 1,

    [Color("success"), Symbol("✓"), LocalizationAttribute("StatusResolved", "Çözüldü")]

    Resolved = 2,

    [Color("danger"), Symbol("×"), LocalizationAttribute("StatusRejected", "Reddedildi")]

    Rejected = 3
 
}
