using Attributes;
 
namespace Enums;
 
public enum Operation

{

    [Color("success"), LocalizationAttribute("Insert")]

    [Symbol("➕")]

    Insert = 1,
 
    [Color("warning"), LocalizationAttribute("Update")]

    [Symbol("✏️")]

    Update = 0,
 
    [Color("danger"), LocalizationAttribute("Delete")]

    [Symbol("🗑️")]

    Delete = -1,

}

 