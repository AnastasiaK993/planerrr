using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using Planer.Models;
using Planer.Services;

namespace Planer.Page
{
    public partial class TargetCreatePage
    {
        private List<TaskDraft> _tasks = new();

        public TargetCreatePage()
        {
            InitializeComponent();

            if (Session.EditTarget != null)
            {
                var t = Session.EditTarget;
                TextBox.Text = t.Text;
                StartDate.SelectedDate = t.StartDate;
                EndDate.SelectedDate = t.EndDate;
            }
        }

        private void AddTask_Click(object sender, RoutedEventArgs e)
        {
            NavigationService?.Navigate(new TaskCreatePage());
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TextBox.Text))
            { Msg.Text = "Введи название цели"; return; }

            if (StartDate.SelectedDate == null || EndDate.SelectedDate == null)
            { Msg.Text = "Выбери даты"; return; }

            if (EndDate.SelectedDate < StartDate.SelectedDate)
            { Msg.Text = "Конец не может быть раньше начала"; return; }

            if (Session.EditTarget != null)
            {
              
                    SaveButton.Content = "Изменить";
                DatabaseService.UpdateTarget(Session.EditTarget.IdTarget,
                    TextBox.Text, StartDate.SelectedDate.Value, EndDate.SelectedDate.Value);
                Session.EditTarget = null;
                NavigationService?.Navigate(new TargetPage());
                return;
            }

            var idProfile = Session.CurrentUser?.IdProfile ?? 0;
            int idTarget = DatabaseService.AddTarget(
                TextBox.Text, StartDate.SelectedDate.Value, EndDate.SelectedDate.Value, idProfile);

            foreach (var t in _tasks)
            {
                int idTask = DatabaseService.AddTask( t.Text, t.StartDate, t.EndDate, idTarget, idProfile, t.IdPriority);

                foreach (var s in t.SubTasks)
                    DatabaseService.AddSubTask(s.Text, s.StartDate, s.EndDate, idTask, 0);

                DatabaseService.RecalculateTaskExperience(idTask);
            }

            NavigationService?.Navigate(new TargetPage());
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            Session.EditTarget = null;
            NavigationService?.Navigate(new TargetPage());
        }
    }
}