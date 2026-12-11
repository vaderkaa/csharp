using System.Reflection;
using MiniMod.Contracts;

namespace DoubleXPMod;

[ModInfo("Double XP", "1.0.0", Author = "Autor")]
public class DoubleXP : IMod {
    [ModSetting("Double experience multiplier")]
    private readonly int _multiplier = 2;

    public void Apply(object game) {
        string fieldName = "_experienceMultiplier";

        Type gameType = game.GetType();

        FieldInfo? fInfo = gameType.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance); // prywatne pole instancyjne
        if(fInfo is null)
        {
            Console.WriteLine("[Double XP] Error");
            return;
        }

        string methodName = "CalculateExperience";

        MethodInfo? mInfo = gameType.GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance)!; // prywatne pole instancyjne, ! oznacza, ze nie bedzie nulla

        int oldRes = (int)mInfo.Invoke(game, null)!; // na jakiej klasie i jakie parametry (tutaj bezparametrowa)
        // dla konstruktora null, costam

        fInfo.SetValue(game, oldRes);

        int newRes = (int)mInfo.Invoke(game, null)!;

        if(oldRes * _multiplier == newRes)
        {
            Console.WriteLine("[Double XP] OK");
        }
        else
        {
            Console.WriteLine("[Double XP] Not OK");
        }
    }
}
