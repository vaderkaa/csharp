//#define STAGE1
//#define STAGE2
//#define STAGE3
#if STAGE1 && STAGE2 && STAGE3
using FormValidator.App;
using FormValidator.Lib;

Registration[] registrations =
[
    new() { Login = "ann", Age = 25, Address = new Address { City = "Warsaw", PostalCode = "00-662" } },
    new() { Login = "averyveryverylonglogin", Age = 15, Address = new Address { PostalCode = "0000-662" } },
    new() { Login = "  ", Age = 200 },
];

foreach (Registration registration in registrations)
{
    Console.WriteLine($"Registration of '{registration.Login}':");
    List<ValidationError> errors = Validator.Validate(registration);
    if (errors.Count == 0)
        Console.WriteLine("  OK");
    foreach (ValidationError error in errors)
        Console.WriteLine($"  {error.Property}: {error.Message}");
}
#else
Console.WriteLine("Enable STAGE1, STAGE2 and STAGE3 in Stage.props to run the validator.");
#endif
