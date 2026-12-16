#if STAGE1 && STAGE2 && STAGE3
using FormValidator.Lib;

namespace FormValidator.App;

public class Registration
{
    [Required]
    [MaxLength(10)]
    public string? Login { get; set; }

    [Range(18, 120)]
    public int Age { get; set; }

    [Required]
    [Nested]
    public Address? Address { get; set; }
}

public class Address
{
    [Required]
    public string? City { get; set; }

    [Required]
    [MaxLength(6)]
    public string? PostalCode { get; set; }
}
#endif
