using System;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Planer.Services;

namespace Planer.Page
{
    public partial class PersonaPage
    {
        
        private static readonly int[] Thresholds = { 0, 100, 250, 450, 700 };

        public PersonaPage()
        {
            InitializeComponent();
            Refresh();
        }

        private void Refresh() // сразу опыт из базы
        {
            if (Session.CurrentPersona == null || Session.CurrentUser == null) return;

            NameText.Text = string.IsNullOrWhiteSpace(Session.CurrentPersona.Name)
                ? "Безымянный"
                : Session.CurrentPersona.Name;

            var user = DatabaseService.GetUserById(Session.CurrentUser.IdProfile);
            int totalExp = user?.AllExperience ?? 0;

            int level = 1;
            for (int i = 0; i < Thresholds.Length; i++)
                if (totalExp >= Thresholds[i]) level = i + 1;

            LevelText.Text = $"Уровень {level}";

            int currentThreshold = Thresholds[Math.Min(level - 1, Thresholds.Length - 1)];
            int nextThreshold = level < Thresholds.Length ? Thresholds[level]: currentThreshold + 100;

            int currentInLevel = totalExp - currentThreshold;
            int needForNext = nextThreshold - currentThreshold;

            ExpBar.Minimum = 0;
            ExpBar.Maximum = needForNext;
            ExpBar.Value = Math.Max(0, Math.Min(currentInLevel, needForNext));
            ExpText.Text = $"{currentInLevel} / {needForNext} опыта";

            PersonaImage.Source = LoadImageForLevel(level);
        }

        private BitmapImage? LoadImageForLevel(int level)
        {
            string baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Avatars");
            int shown = Math.Min(Math.Max(level, 1), Thresholds.Length);

            string path = Path.Combine(baseDir, $"level{shown}.png");
            if (!File.Exists(path))
                path = Path.Combine(baseDir, $"level{shown}.jpg");
            if (!File.Exists(path))
                path = Path.Combine(baseDir, "level1.png");
            if (!File.Exists(path))
                return null;

            return new BitmapImage(new Uri(path));
        }
    }
}