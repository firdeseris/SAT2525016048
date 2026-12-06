using Attributes;

namespace Enums;

public enum Operation
 
{
 
    [DisplayText("Ekleme")]
 
    [Symbol("+")]
 
    [Color("success")]
 
    Insert = 1,

    [DisplayText("Güncelleme")]
 
    [Symbol("~")]
 
    [Color("warning")]
 
    Update = 0,

    [DisplayText("Silme")]
 
    [Symbol("-")]
 
    [Color("danger")]
 
    Delete = -1
 
}
