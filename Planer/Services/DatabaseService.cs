using Microsoft.Data.SqlClient;
using Planer.Models;

namespace Planer.Services
{
    public static class DatabaseService
    {
        private const string ConnStr =
            @"Server=localhost\SQLEXPRESS;Database=BDplaner;Trusted_Connection=True;TrustServerCertificate=True;";

        public static UserProfile? Login(string username, string password)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT IdProfile, IdPersona, username, password, allexperience " +
                "FROM UserProfile WHERE username = @u AND password = @p", conn);
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@p", password);

            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                return new UserProfile
                {
                    IdProfile = r.GetInt32(0),
                    IdPersona = r.IsDBNull(1) ? null : r.GetInt32(1),
                    Username = r.IsDBNull(2) ? null : r.GetString(2),
                    Password = r.GetString(3),
                    AllExperience = r.IsDBNull(4) ? 0 : int.Parse(r.GetValue(4).ToString())
                };
            }
            return null;
        }
        public static void SetTargetDayColor(int idTarget, DateTime day, string color)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(@"
        IF EXISTS (SELECT 1 FROM TargetDayColor WHERE IDTarget = @t AND Day = @d)
            UPDATE TargetDayColor SET Color = @c WHERE IDTarget = @t AND Day = @d
        ELSE
            INSERT INTO TargetDayColor (IDTarget, Day, Color) VALUES (@t, @d, @c)", conn);
            cmd.Parameters.AddWithValue("@t", idTarget);
            cmd.Parameters.AddWithValue("@d", day.Date);
            cmd.Parameters.AddWithValue("@c", color);
            cmd.ExecuteNonQuery();
        }

        public static Dictionary<DateTime, string> GetDayColors(int idProfile)
        {
            var result = new Dictionary<DateTime, string>();
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(@"
        SELECT tdc.Day, tdc.Color
        FROM TargetDayColor tdc
        JOIN Target t ON t.IDTarget = tdc.IDTarget
        WHERE t.IDprofile = @p", conn);
            cmd.Parameters.AddWithValue("@p", idProfile);

            using var r = cmd.ExecuteReader();
            while (r.Read())
                result[r.GetDateTime(0).Date] = r.GetString(1);

            return result;
        }
        public static void RemoveTargetDayColor(int idTarget, DateTime day)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "DELETE FROM TargetDayColor WHERE IDTarget = @t AND Day = @d", conn);
            cmd.Parameters.AddWithValue("@t", idTarget);
            cmd.Parameters.AddWithValue("@d", day.Date);
            cmd.ExecuteNonQuery();
        }

        public static List<Target> GetTargetsForCalendar(int idProfile)
        {
            return GetTargets(idProfile);
        }
        public static bool UserExists(string username)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM UserProfile WHERE username = @u", conn);
            cmd.Parameters.AddWithValue("@u", username);
            return (int)cmd.ExecuteScalar() > 0;
        }

        public static int Register(string username, string password)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();

            using var cmd1 = new SqlCommand(
                "INSERT INTO Persona (name, stage, experience) OUTPUT INSERTED.IdPersona VALUES ('', '1', 0)", conn);
            int idPersona = (int)cmd1.ExecuteScalar();

            using var cmd2 = new SqlCommand(
                "INSERT INTO UserProfile (IdPersona, username, password, allexperience) " +
                "OUTPUT INSERTED.IdProfile VALUES (@ip, @u, @p, 0)", conn);
            cmd2.Parameters.AddWithValue("@ip", idPersona);
            cmd2.Parameters.AddWithValue("@u", username);
            cmd2.Parameters.AddWithValue("@p", password);
            return (int)cmd2.ExecuteScalar();
        }

        public static Persona? GetPersona(int idPersona)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT IdPersona, name, stage, photolink, experience FROM Persona WHERE IdPersona = @id", conn);
            cmd.Parameters.AddWithValue("@id", idPersona);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new Persona
            {
                IdPersona = r.GetInt32(0),
                Name = r.IsDBNull(1) ? "" : r.GetString(1),
                Stage = r.IsDBNull(2) ? "1" : r.GetValue(2)?.ToString() ?? "1",
                PhotoLink = r.IsDBNull(3) ? null : r.GetString(3),
                Experience = r.IsDBNull(4) ? 0 : int.TryParse(r.GetValue(4)?.ToString(), out var ex) ? ex : 0
            };
        }

        public static void UpdatePersona(Persona p)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE Persona SET name = @n, photolink = @ph WHERE IdPersona = @id", conn);
            cmd.Parameters.AddWithValue("@n", p.Name);
            cmd.Parameters.AddWithValue("@ph", (object?)p.PhotoLink ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@id", p.IdPersona);
            cmd.ExecuteNonQuery();
        }
        public static List<Target> GetTargets(int idProfile)
        {
            var list = new List<Target>();
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT IDTarget, status, text, StartDate, EndDate, IDprofile " +
                "FROM Target WHERE IDprofile = @p", conn);
            cmd.Parameters.AddWithValue("@p", idProfile);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new Target
                {
                    IdTarget = r.GetInt32(0),
                    Status = !r.IsDBNull(1) && r.GetBoolean(1),
                    Text = r.IsDBNull(2) ? "" : r.GetString(2),
                    StartDate = r.IsDBNull(3) ? null : r.GetDateTime(3),
                    EndDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
                    IdProfile = r.IsDBNull(5) ? 0 : r.GetInt32(5)
                });
            }
            return list;
        }

        public static int GetTargetProgress(int idTarget)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(@"
        SELECT COUNT(*) AS total,
               SUM(CASE WHEN st.status = 1 THEN 1 ELSE 0 END) AS done
        FROM TaskItem t
        JOIN SubTask st ON st.IDTask = t.IDTask
        WHERE t.IDTarget = @t", conn);
            cmd.Parameters.AddWithValue("@t", idTarget);

            using var r = cmd.ExecuteReader();
            if (!r.Read()) return 0;

            int total = r.GetInt32(0);
            int done = r.IsDBNull(1) ? 0 : r.GetInt32(1);

            if (total == 0) return 0;
            return (int)Math.Round(100.0 * done / total);
        }

        public static List<TaskItem> GetTasksByTarget(int idTarget)
        {
            var list = new List<TaskItem>();
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT IDTask, status, text, StartDate, EndDate, IDTarget, IDprofile, IDpriority " +
                "FROM TaskItem WHERE IDTarget = @t AND (status = 0 OR status IS NULL)", conn);
            cmd.Parameters.AddWithValue("@t", idTarget);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new TaskItem
                {
                    IdTask = r.GetInt32(0),
                    Status = !r.IsDBNull(1) && r.GetBoolean(1),
                    Text = r.IsDBNull(2) ? "" : r.GetString(2),
                    StartDate = r.IsDBNull(3) ? null : r.GetDateTime(3),
                    EndDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
                    IdTarget = r.IsDBNull(5) ? 0 : r.GetInt32(5),
                    IdProfile = r.IsDBNull(6) ? 0 : r.GetInt32(6),
                    IdPriority = r.IsDBNull(7) ? 0 : r.GetInt32(7)
                });
            }
            return list;
        }
        public static List<TaskItem> GetAllTasks(int idProfile)
        {
            var list = new List<TaskItem>();
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT IDTask, status, text, StartDate, EndDate, IDTarget, IDprofile, IDpriority " +
                "FROM TaskItem WHERE IDprofile = @p AND (status = 0 OR status IS NULL)", conn);
            cmd.Parameters.AddWithValue("@p", idProfile);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new TaskItem
                {
                    IdTask = r.GetInt32(0),
                    Status = !r.IsDBNull(1) && r.GetBoolean(1),
                    Text = r.IsDBNull(2) ? "" : r.GetString(2),
                    StartDate = r.IsDBNull(3) ? null : r.GetDateTime(3),
                    EndDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
                    IdTarget = r.IsDBNull(5) ? 0 : r.GetInt32(5),
                    IdProfile = r.IsDBNull(6) ? 0 : r.GetInt32(6),
                    IdPriority = r.IsDBNull(7) ? 0 : r.GetInt32(7)
                });
            }
            return list;
        }

        public static List<SubTask> GetSubTasks(int idTask)
        {
            var list = new List<SubTask>();
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT IDSubtask, IDTask, status, text, StartDate, EndDate, experience " +
                "FROM SubTask WHERE IDTask = @t", conn);
            cmd.Parameters.AddWithValue("@t", idTask);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new SubTask
                {
                    IdSubtask = r.GetInt32(0),
                    IdTask = r.GetInt32(1),
                    Status = !r.IsDBNull(2) && r.GetBoolean(2),
                    Text = r.IsDBNull(3) ? "" : r.GetString(3),
                    StartDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
                    EndDate = r.IsDBNull(5) ? null : r.GetDateTime(5),
                    Experience = r.IsDBNull(6) ? 0 : Convert.ToDouble(r.GetValue(6))
                });
            }
            return list;
        }

        public static void UpdateSubTaskStatus(int idSubtask, bool status, int idProfile)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();

            double exp = 0;
            using (var c = new SqlCommand("SELECT experience FROM SubTask WHERE IDSubtask = @id", conn))
            {
                c.Parameters.AddWithValue("@id", idSubtask);
                var v = c.ExecuteScalar();
                if (v != null && v != DBNull.Value) exp = Convert.ToDouble(v);
            }

            using (var c = new SqlCommand("UPDATE SubTask SET status = @s WHERE IDSubtask = @id", conn))
            {
                c.Parameters.AddWithValue("@s", status);
                c.Parameters.AddWithValue("@id", idSubtask);
                c.ExecuteNonQuery();
            }

            if (status)
                AddExperienceToProfile(idProfile, exp);    // поставили — плюс
            else
                AddExperienceToProfile(idProfile, -exp);   // сняли — минус
        }

        public static void UpdateSubTaskStatus(int idSubtask, bool status)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE SubTask SET status = @s WHERE IDSubtask = @id", conn);
            cmd.Parameters.AddWithValue("@s", status);
            cmd.Parameters.AddWithValue("@id", idSubtask);
            cmd.ExecuteNonQuery();
        }

        public static string GetTargetName(int idTarget)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT text FROM Target WHERE IDTarget = @id", conn);
            cmd.Parameters.AddWithValue("@id", idTarget);
            var res = cmd.ExecuteScalar();
            return res?.ToString() ?? "";
        }
        public static int AddTarget(string text, DateTime start, DateTime end, int idProfile)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "INSERT INTO Target (status, text, StartDate, EndDate, IDprofile) " +
                "OUTPUT INSERTED.IDTarget VALUES (0, @t, @s, @e, @p)", conn);
            cmd.Parameters.AddWithValue("@t", text);
            cmd.Parameters.AddWithValue("@s", start.Date);
            cmd.Parameters.AddWithValue("@e", end.Date);
            cmd.Parameters.AddWithValue("@p", idProfile);
            return (int)cmd.ExecuteScalar();
        }

        public static int AddTask(string text, DateTime start, DateTime end,
                                  int idTarget, int idProfile, int idPriority)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "INSERT INTO TaskItem (status, text, StartDate, EndDate, IDTarget, IDprofile, IDpriority) " +
                "OUTPUT INSERTED.IDTask VALUES (0, @t, @s, @e, @tg, @p, @pr)", conn);
            cmd.Parameters.AddWithValue("@t", text);
            cmd.Parameters.AddWithValue("@s", start.Date);
            cmd.Parameters.AddWithValue("@e", end.Date);
            cmd.Parameters.AddWithValue("@tg", idTarget > 0 ? idTarget : (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@p", idProfile);
            cmd.Parameters.AddWithValue("@pr", idPriority);
            return (int)cmd.ExecuteScalar();
        }

        public static void AddSubTask(string text, DateTime start, DateTime end,
                                      int idTask, double experience)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "INSERT INTO SubTask (IDTask, status, text, StartDate, EndDate, experience) " +
                "VALUES (@t, 0, @txt, @s, @e, @exp)", conn);
            cmd.Parameters.AddWithValue("@t", idTask);
            cmd.Parameters.AddWithValue("@txt", text);
            cmd.Parameters.AddWithValue("@s", start.Date);
            cmd.Parameters.AddWithValue("@e", end.Date);
            cmd.Parameters.AddWithValue("@exp", experience);
            cmd.ExecuteNonQuery();
        }

        public static List<Priority> GetPriorities()
        {
            var list = new List<Priority>();
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand("SELECT IDPriority, NamePriority FROM Priority", conn);
            using var r = cmd.ExecuteReader();
            while (r.Read())
                list.Add(new Priority
                {
                    IdPriority = r.GetInt32(0),
                    NamePriority = r.IsDBNull(1) ? "" : r.GetString(1)
                });
            return list;
        }

        public static void AddExperienceToProfile(int idProfile, double exp)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE UserProfile SET allexperience = ISNULL(allexperience, 0) + @e WHERE IDprofile = @p", conn);
            cmd.Parameters.AddWithValue("@e", exp);
            cmd.Parameters.AddWithValue("@p", idProfile);
            cmd.ExecuteNonQuery();
        }

        public static void UpdateSubTaskExperience(int idSubtask, double exp)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE SubTask SET experience = @e WHERE IDSubtask = @id", conn);
            cmd.Parameters.AddWithValue("@e", exp);
            cmd.Parameters.AddWithValue("@id", idSubtask);
            cmd.ExecuteNonQuery();
        }

        public static void RecalculateTaskExperience(int idTask)
        {
            var subs = GetSubTasks(idTask);
            if (subs.Count == 0) return;
            double each = 100.0 / subs.Count;
            foreach (var s in subs)
                UpdateSubTaskExperience(s.IdSubtask, each);
        }
        public static void UpdateTaskStatus(int idTask, bool status)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE TaskItem SET status = @s WHERE IDTask = @id", conn);
            cmd.Parameters.AddWithValue("@s", status);
            cmd.Parameters.AddWithValue("@id", idTask);
            cmd.ExecuteNonQuery();
        }
        public static List<TaskItem> GetTasksForDay(DateTime day, int idProfile)
        {
            var list = new List<TaskItem>();
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT IDTask, status, text, StartDate, EndDate, IDTarget, IDprofile, IDpriority " +
                "FROM TaskItem WHERE IDprofile = @p AND StartDate = @d AND (status = 0 OR status IS NULL)", conn);
            cmd.Parameters.AddWithValue("@p", idProfile);
            cmd.Parameters.AddWithValue("@d", day.Date);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new TaskItem
                {
                    IdTask = r.GetInt32(0),
                    Status = !r.IsDBNull(1) && r.GetBoolean(1),
                    Text = r.IsDBNull(2) ? "" : r.GetString(2),
                    StartDate = r.IsDBNull(3) ? null : r.GetDateTime(3),
                    EndDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
                    IdTarget = r.IsDBNull(5) ? 0 : r.GetInt32(5),
                    IdProfile = r.IsDBNull(6) ? 0 : r.GetInt32(6),
                    IdPriority = r.IsDBNull(7) ? 0 : r.GetInt32(7)
                });
            }
            return list;
        }
        public static UserProfile? GetUserById(int idProfile)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT IdProfile, IdPersona, username, password, allexperience FROM UserProfile WHERE IdProfile = @id", conn);
            cmd.Parameters.AddWithValue("@id", idProfile);
            using var r = cmd.ExecuteReader();
            if (!r.Read()) return null;
            return new UserProfile
            {
                IdProfile = r.GetInt32(0),
                IdPersona = r.IsDBNull(1) ? null : r.GetInt32(1),
                Username = r.IsDBNull(2) ? null : r.GetString(2),
                Password = r.GetString(3),
                AllExperience = r.IsDBNull(4) ? 0 : int.Parse(r.GetValue(4).ToString())
            };
        }
        public static void UpdateTarget(int idTarget, string text, DateTime start, DateTime end)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE Target SET text=@t, StartDate=@s, EndDate=@e WHERE IDTarget=@id", conn);
            cmd.Parameters.AddWithValue("@t", text);
            cmd.Parameters.AddWithValue("@s", start.Date);
            cmd.Parameters.AddWithValue("@e", end.Date);
            cmd.Parameters.AddWithValue("@id", idTarget);
            cmd.ExecuteNonQuery();
        }

        public static void UpdateTask(int idTask, string text, DateTime start, DateTime end,
                                      int idTarget, int idPriority)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE TaskItem SET text=@t, StartDate=@s, EndDate=@e, " +
                "IDTarget=@tg, IDpriority=@pr WHERE IDTask=@id", conn);
            cmd.Parameters.AddWithValue("@t", text);
            cmd.Parameters.AddWithValue("@s", start.Date);
            cmd.Parameters.AddWithValue("@e", end.Date);
            cmd.Parameters.AddWithValue("@tg", idTarget > 0 ? idTarget : (object)DBNull.Value);
            cmd.Parameters.AddWithValue("@pr", idPriority);
            cmd.Parameters.AddWithValue("@id", idTask);
            cmd.ExecuteNonQuery();
        }

        public static void UpdateSubTask(int idSubtask, string text, DateTime start, DateTime end)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE SubTask SET text=@t, StartDate=@s, EndDate=@e WHERE IDSubtask=@id", conn);
            cmd.Parameters.AddWithValue("@t", text);
            cmd.Parameters.AddWithValue("@s", start.Date);
            cmd.Parameters.AddWithValue("@e", end.Date);
            cmd.Parameters.AddWithValue("@id", idSubtask);
            cmd.ExecuteNonQuery();
        }
        public static void UpdateTargetStatus(int idTarget, bool status)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE Target SET status = @s WHERE IDTarget = @id", conn);
            cmd.Parameters.AddWithValue("@s", status);
            cmd.Parameters.AddWithValue("@id", idTarget);
            cmd.ExecuteNonQuery();
        }
        public static List<TaskItem> GetCompletedTasks(int idProfile)
        {
            var list = new List<TaskItem>();
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "SELECT IDTask, status, text, StartDate, EndDate, IDTarget, IDprofile, IDpriority " +
                "FROM TaskItem WHERE IDprofile = @p AND status = 1", conn);
            cmd.Parameters.AddWithValue("@p", idProfile);

            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                list.Add(new TaskItem
                {
                    IdTask = r.GetInt32(0),
                    Status = !r.IsDBNull(1) && r.GetBoolean(1),
                    Text = r.IsDBNull(2) ? "" : r.GetString(2),
                    StartDate = r.IsDBNull(3) ? null : r.GetDateTime(3),
                    EndDate = r.IsDBNull(4) ? null : r.GetDateTime(4),
                    IdTarget = r.IsDBNull(5) ? 0 : r.GetInt32(5),
                    IdProfile = r.IsDBNull(6) ? 0 : r.GetInt32(6),
                    IdPriority = r.IsDBNull(7) ? 0 : r.GetInt32(7)
                });
            }
            return list;
        }

        public static void RestoreTask(int idTask)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE TaskItem SET status = 0 WHERE IDTask = @id", conn);
            cmd.Parameters.AddWithValue("@id", idTask);
            cmd.ExecuteNonQuery();
        }
        public static void UpdateUsername(int idProfile, string username)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();
            using var cmd = new SqlCommand(
                "UPDATE UserProfile SET username = @u WHERE IDprofile = @id", conn);
            cmd.Parameters.AddWithValue("@u", username);
            cmd.Parameters.AddWithValue("@id", idProfile);
            cmd.ExecuteNonQuery();
        }
        public static void CloseTaskWithSubTasks(int idTask, int idProfile, bool close)
        {
            using var conn = new SqlConnection(ConnStr);
            conn.Open();

            double exp = 0;
            using (var c = new SqlCommand(
                close
                    ? "SELECT ISNULL(SUM(experience), 0) FROM SubTask WHERE IDTask = @t AND (status = 0 OR status IS NULL)"
                    : "SELECT ISNULL(SUM(experience), 0) FROM SubTask WHERE IDTask = @t AND status = 1",
                conn))
            {
                c.Parameters.AddWithValue("@t", idTask);
                var v = c.ExecuteScalar();
                if (v != null && v != DBNull.Value) exp = Convert.ToDouble(v);
            }

            using (var c = new SqlCommand(
                "UPDATE TaskItem SET status = @s WHERE IDTask = @id", conn))
            {
                c.Parameters.AddWithValue("@s", close);
                c.Parameters.AddWithValue("@id", idTask);
                c.ExecuteNonQuery();
            }

            using (var c = new SqlCommand(
                "UPDATE SubTask SET status = @s WHERE IDTask = @id", conn))
            {
                c.Parameters.AddWithValue("@s", close);
                c.Parameters.AddWithValue("@id", idTask);
                c.ExecuteNonQuery();
            }

            if (exp > 0)
                AddExperienceToProfile(idProfile, close ? exp : -exp);
        }
    }
}