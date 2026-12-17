using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace SharpArgs;

[AttributeUsage(AttributeTargets.Property)]
public class FlagAttribute : Attribute
{
    public string Id { get; }
    public char Short { get; }
    public string? Long { get; set; } = null;
    public string? Help { get; set; } = null;

    public FlagAttribute(string id, char short_argument)
    {
        Id = id;
        Short = short_argument;
    }
}
