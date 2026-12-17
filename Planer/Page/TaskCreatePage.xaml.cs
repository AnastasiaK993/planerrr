using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Planer.Models;
using Planer.Services;

namespace Planer.Page
{
    public partial class TaskCreatePage
    {
        private List<SubTaskDraft> _subs = new();

        public TaskCreatePage()
        {
            InitializeComponent();

            if (Session.CurrentUser != null)
                TargetCombo.ItemsSource = DatabaseService.GetTargets(Session.CurrentUser.IdProfile);

            PriorityCombo.ItemsSource = DatabaseService.GetPriorities();
            if (PriorityCombo.Items.Count > 0) PriorityCombo.SelectedIndex = 0;

            StartDate.SelectedDate = DateTime.Today;
            EndDate.SelectedDate = DateTime.Today;
            SubStart.SelectedDate = DateTime.Today;
            SubEnd.SelectedDate = DateTime.Today;

            if (Session.EditTask != null)
            {
                var t = Session.EditTask;
                TextBox.Text = t.Text;
                StartDate.SelectedDate = t.StartDate;
                EndDate.SelectedDate = t.EndDate;

                if (t.IdTarget > 0 && TargetCombo.ItemsSource is List<Target> targets)
                    TargetCombo.SelectedItem = targets.FirstOrDefault(x => x.IdTarget == t.IdTarget);

                if (PriorityCombo.ItemsSource is List<Priority> prs)
                    PriorityCombo.SelectedItem = prs.FirstOrDefault(x => x.IdPriority == t.IdPriority);
            }
        }

        private void AddSubTask_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SubTextBox.Text)) return;

            var s = SubStart.SelectedDate ?? DateTime.Today;
            var en = SubEnd.SelectedDate ?? DateTime.Today;
            if (en < s) return;

            _subs.Add(new SubTaskDraft
            {
                Text = SubTextBox.Text,
                StartDate = s,
                EndDate = en
            });

            SubTasksPanel.Children.Add(new TextBlock
            {
                Text = "• " + SubTextBox.Text,
                FontSize = 13
            });

            SubTextBox.Text = "";
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TextBox.Text))
            { Msg.Text = "Введи название задачи"; return; }

            if (StartDate.SelectedDate == null || EndDate.SelectedDate == null)
            { Msg.Text = "Выбери даты"; return; }

            if (EndDate.SelectedDate < StartDate.SelectedDate)
            { Msg.Text = "Конец не может быть раньше начала"; return; }

            var target = TargetCombo.SelectedItem as Target;
            var priority = PriorityCombo.SelectedItem as Priority;

            if (Session.EditTask != null)
            {
                SaveButton.Content = "Изменить";
                DatabaseService.UpdateTask(Session.EditTask.IdTask,
                    TextBox.Text, StartDate.SelectedDate.Value, EndDate.SelectedDate.Value,
                    target?.IdTarget ?? 0, priority?.IdPriority ?? 1);
                Session.EditTask = null;
                NavigationService?.Navigate(new TaskPage());
                return;
            }

            int idProfile = Session.CurrentUser?.IdProfile ?? 0;
            int idTask = DatabaseService.AddTask(
                TextBox.Text, StartDate.SelectedDate.Value, EndDate.SelectedDate.Value,
                target?.IdTarget ?? 0, idProfile, priority?.IdPriority ?? 1);

            foreach (var s in _subs)
                DatabaseService.AddSubTask(s.Text, s.StartDate, s.EndDate, idTask, 0);

            DatabaseService.RecalculateTaskExperience(idTask);

            NavigationService?.Navigate(new TaskPage());
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            Session.EditTask = null;
            NavigationService?.Navigate(new TaskPage());
        }
    }

    public class TaskDraft
    {
        public string Text { get; set; } = "";
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int IdPriority { get; set; }
        public List<SubTaskDraft> SubTasks { get; set; } = new();
    }

    public class SubTaskDraft
    {
        public string Text { get; set; } = "";
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }
}