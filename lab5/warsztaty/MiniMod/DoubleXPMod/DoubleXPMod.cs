using System.Reflection; // dla Type, FieldInfo, MethodInfo, BindingFlags...
using MiniMod.Contracts; // dla IMod i moich atrybutow

namespace DoubleXPMod;

[ModInfo("Double XP", "1.0.0", Author = "Autor")] // jakos tam sobie nazywamy
public class DoubleXP : IMod // ta klasa jest modem, implementuje metode Apply
{
    [ModSetting("Experience multiplier")]
    private readonly int _multiplier = 2;

    public void Apply(object game)
    {
        string fieldName = "_experienceMultiplier";

        Type gameType = game.GetType(); // ta klasa nie zna typu Game w czasie kompilacji
        // bo IMod musialby znac typ Game, a ma nie znac

        FieldInfo? fInfo = gameType.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance); // prywatne pole instancyjne
        // szuka w metadanych klasy Game pola o szukanej nazwie, pola prywatnego i zwyklego, niestatycznego
        if (fInfo is null) // zabezpieczenie
        {
            Console.WriteLine("[Double XP] Error");
            return;
        }

        string methodName = "CalculateExperience";

        MethodInfo? mInfo = gameType.GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance); // prywatna metoda instancyjna
        // szuka prywatnej, niestatycznej metody o zadanej nazwie
        if (mInfo is null) // zabezpieczenie
        {
            Console.WriteLine("[Double XP] Error");
            return;
        }

        int oldRes = (int)mInfo.Invoke(game, null)!; // na jakiej klasie i jakie parametry (tutaj bezparametrowa)
                                                     // dla konstruktora null, costam
                                                     // odpowiednik game.CalculateExperience(), Invoke zwraca object? wiec rzutujemy na int

        fInfo.SetValue(game, _multiplier);
        // nadpisuje prywatne pole fInfo (czyli _experienceMultiplier) w konkretnym obiekcie game wartoscia 2 (_multiplier)
        // mimo, ze to pole w klasie Game jest private, refleksja omija ta bariere

        int newRes = (int)mInfo.Invoke(game, null)!; // ponownie wywoluje metode na obiekcie game, ale juz po zmianie mnoznika

        if (oldRes * _multiplier == newRes) // sprawdzenie czy mod dziala
            Console.WriteLine("[Double XP] OK");
        else
            Console.WriteLine("[Double XP] Not OK");
    }
}