namespace Game;

public class ExperienceSystem {
    private readonly int _experienceMultiplier = 1;

    public void DefeatEnemy() {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine($"[Game] Player gained {CalculateExperience()} XP!");
        Console.ResetColor();
    }

    private int CalculateExperience() {
        return 100 * _experienceMultiplier;
    }
}
