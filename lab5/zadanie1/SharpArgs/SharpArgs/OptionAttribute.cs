using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharpArgs;

[AttributeUsage(AttributeTargets.Property)]
public class OptionAttribute : Attribute
{
    public string Id { get; }
    public char Short { get; }
    public string? Long { get; set; } = null;
    public string? Default { get; set; } = null;
    public bool Required { get; set; } = true;
    public string? Help { get; set; } = null;

    public OptionAttribute(string id, char short_argument)
    {
        Id = id;
        Short = short_argument;
    }
}
