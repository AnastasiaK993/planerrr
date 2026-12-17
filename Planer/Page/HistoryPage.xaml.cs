using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Planer.Models;
using Planer.Services;

namespace Planer.Page
{
    public partial class HistoryPage
    {
        public HistoryPage()
        {
            InitializeComponent();
            LoadHistory();
        }

        private void LoadHistory()
        {
            HistoryPanel.Children.Clear();

            if (Session.CurrentUser == null) return;

            var tasks = DatabaseService.GetCompletedTasks(Session.CurrentUser.IdProfile);

            string q = SearchBox.Text.Trim().ToLower();
            if (!string.IsNullOrWhiteSpace(q))
                tasks = tasks.FindAll(t => (t.Text ?? "").ToLower().Contains(q));

            if (tasks.Count == 0)
            {
                HistoryPanel.Children.Add(new TextBlock
                {
                    Text = "Нет закрытых задач",
                    FontSize = 14,
                    Foreground = Brushes.Gray,
                    Margin = new Thickness(8)
                });
                return;
            }

            foreach (var t in tasks)
                HistoryPanel.Children.Add(CreateHistoryRow(t));
        }

        private FrameworkElement CreateHistoryRow(TaskItem task)
        {
            var row = new Border
            {
                Background = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromRgb(180, 160, 140)),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8),
                Margin = new Thickness(0, 0, 0, 6),
                Tag = task
            };

            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var title = new TextBlock
            {
                Text = task.Text ?? "Без названия",
                FontSize = 15,
                TextDecorations = TextDecorations.Strikethrough,
                Foreground = Brushes.Gray,
                VerticalAlignment = VerticalAlignment.Center
            };
            grid.Children.Add(title);

            var restore = new Button
            {
                Content = "Вернуть",
                Width = 90,
                Tag = task
            };
            restore.Click += (s, e) =>
            {
                var t = (TaskItem)((Button)s).Tag;
                DatabaseService.RestoreTask(t.IdTask);
                LoadHistory();
            };
            Grid.SetColumn(restore, 1);
            grid.Children.Add(restore);

            row.Child = grid;
            return row;
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadHistory();
        }
    }
}