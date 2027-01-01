namespace Task6.Models;

internal record TrailerStyle(
    string Font, string Accent, bool LowerCaptions, bool Uppercase,
    int TitleSize, int Tracking, string[] Grades, string[] Transitions, string[] Animations);

