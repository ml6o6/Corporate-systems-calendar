using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace Calendar
{
    public partial class Form1 : Form
    {
        // UI
        private MonthCalendar calendar;
        private Label lblDate, lblDow, lblStatus, lblCount;
        private TextBox txtNote, txtSearch;
        private ListBox lstNotes;

        // Данные
        private readonly Dictionary<DateTime, List<string>> notes = new();
        private readonly (int m, int d)[] holidays =
        {
            (1,1),(1,7),(2,23),(3,8),(5,1),(5,9),(6,12),(11,4)
        };

        public Form1()
        {
            InitializeComponent();
            BuildUI();
        }

        // Построение интерфейса
        private void BuildUI()
        {
            Text = "Календарь";
            Size = new Size(780, 520);
            StartPosition = FormStartPosition.CenterScreen;

            //Календарь
            calendar = new MonthCalendar
            {
                Location = new Point(10, 10),
                MaxSelectionCount = 1
            };
            calendar.AnnuallyBoldedDates = holidays
                .Select(h => new DateTime(2000, h.m, h.d)).ToArray();
            calendar.DateSelected += OnDateSelected;
            calendar.DateChanged += (_, __) => BoldWeekendsOfSelectedMonth();
            Controls.Add(calendar);

            //Карточка дня
            var infoPanel = new Panel
            {
                Location = new Point(260, 10),
                Size = new Size(500, 110),
                BorderStyle = BorderStyle.FixedSingle
            };
            lblDate = NewLabel(10, 8, 14, FontStyle.Bold);
            lblDow = NewLabel(10, 36, 12, FontStyle.Italic);
            lblStatus = NewLabel(10, 64, 12, FontStyle.Bold);
            lblCount = NewLabel(10, 88, 10, FontStyle.Regular);
            infoPanel.Controls.AddRange(new Control[] { lblDate, lblDow, lblStatus, lblCount });
            Controls.Add(infoPanel);

            //Поиск дня
            var searchGroup = new GroupBox
            {
                Text = "Поиск дня",
                Location = new Point(260, infoPanel.Bottom + 8),
                Size = new Size(500, 60)
            };
            txtSearch = new TextBox { Location = new Point(10, 25), Width = 160 };
            var btnFind = new Button { Text = "Найти", Location = new Point(180, 23), Width = 80 };
            btnFind.Click += (_, __) => FindDay();
            searchGroup.Controls.AddRange(new Control[] { txtSearch, btnFind });
            Controls.Add(searchGroup);

            //Заметки
            var notesGroup = new GroupBox
            {
                Text = "Заметки",
                Location = new Point(260, searchGroup.Bottom + 8),
                Size = new Size(500, 280)
            };
            lstNotes = new ListBox { Location = new Point(10, 20), Size = new Size(480, 150) };
            txtNote = new TextBox { Location = new Point(10, 180), Size = new Size(480, 50), Multiline = true };
            var btnAdd = new Button { Text = "Добавить", Location = new Point(10, 235), Width = 100 };
            var btnDel = new Button { Text = "Удалить", Location = new Point(120, 235), Width = 100 };
            btnAdd.Click += (_, __) => AddNote();
            btnDel.Click += (_, __) => DeleteSelectedNote();
            notesGroup.Controls.AddRange(new Control[] { lstNotes, txtNote, btnAdd, btnDel });
            Controls.Add(notesGroup);

            //Инициализация
            var today = DateTime.Today;
            calendar.SetDate(today);
            UpdateDayCard(today);
            LoadNotesFor(today);
            BoldWeekendsOfSelectedMonth();
        }

        //Утилита для меток
        private static Label NewLabel(int x, int y, int size, FontStyle style) =>
            new Label { Location = new Point(x, y), AutoSize = true, Font = new Font("Segoe UI", size, style) };

        //Обработчики
        private void OnDateSelected(object sender, DateRangeEventArgs e)
        {
            var d = e.Start.Date;
            UpdateDayCard(d);
            LoadNotesFor(d);
            BoldWeekendsOfSelectedMonth();
        }

        //Cтатуса дня
        private bool IsHoliday(DateTime d) => holidays.Any(h => h.m == d.Month && h.d == d.Day);
        private static bool IsWeekend(DateTime d) => d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

        private void UpdateDayCard(DateTime d)
        {
            var ru = new CultureInfo("ru-RU");
            lblDate.Text = d.ToString("dd MMMM yyyy", ru);

            var dow = ru.DateTimeFormat.GetDayName(d.DayOfWeek);
            lblDow.Text = char.ToUpper(dow[0]) + dow[1..];

            if (IsHoliday(d)) { lblStatus.Text = "Праздник"; lblStatus.ForeColor = Color.Red; }
            else if (IsWeekend(d)) { lblStatus.Text = "Выходной"; lblStatus.ForeColor = Color.Green; }
            else { lblStatus.Text = "Рабочий день"; lblStatus.ForeColor = Color.Blue; }

            lblCount.Text = $"Заметок: {(notes.TryGetValue(d, out var list) ? list.Count : 0)}";
            lblCount.ForeColor = notes.TryGetValue(d, out var l) && l.Count > 0 ? Color.ForestGreen : Color.DimGray;
        }

        //Заметки
        private void LoadNotesFor(DateTime d)
        {
            lstNotes.BeginUpdate();
            lstNotes.Items.Clear();
            if (notes.TryGetValue(d, out var list))
                lstNotes.Items.AddRange(list.ToArray());
            lstNotes.EndUpdate();
        }

        private void AddNote()
        {
            var d = calendar.SelectionStart.Date;
            var t = (txtNote.Text ?? string.Empty).Trim();
            if (t.Length == 0) return;

            if (!notes.TryGetValue(d, out var list))
                notes[d] = list = new List<string>();

            list.Add(t);
            txtNote.Clear();
            LoadNotesFor(d);
            UpdateDayCard(d);
        }

        private void DeleteSelectedNote()
        {
            var d = calendar.SelectionStart.Date;
            if (!notes.TryGetValue(d, out var list) || list.Count == 0) return;

            int i = lstNotes.SelectedIndex;
            if (i < 0) return;

            list.RemoveAt(i);
            if (list.Count == 0) notes.Remove(d);

            LoadNotesFor(d);
            UpdateDayCard(d);
        }

        // Подсветка выходных
        private void BoldWeekendsOfSelectedMonth()
        {
            var b = calendar.SelectionStart.Date;
            var first = new DateTime(b.Year, b.Month, 1);
            var last = first.AddMonths(1).AddDays(-1);

            calendar.BoldedDates = Enumerable
                .Range(0, (last - first).Days + 1)
                .Select(i => first.AddDays(i))
                .Where(IsWeekend)
                .ToArray();

            calendar.UpdateBoldedDates();
        }

        // Поиск дня
        private void FindDay()
        {
            var text = (txtSearch.Text ?? string.Empty).Trim();
            var ru = new CultureInfo("ru-RU");
            var formats = new[] { "dd.MM.yyyy", "d.M.yyyy", "dd/MM/yyyy" };

            if (!DateTime.TryParseExact(text, formats, ru, DateTimeStyles.None, out var d))
            {
                MessageBox.Show("Введите дату в формате дд.мм.гггг", "Поиск дня",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            calendar.SetDate(d);
            UpdateDayCard(d);
            LoadNotesFor(d);
            BoldWeekendsOfSelectedMonth();

            MessageBox.Show($"{d:dd MMMM yyyy} • {ru.DateTimeFormat.GetDayName(d.DayOfWeek)}\n{lblStatus.Text}\n{lblCount.Text}",
                "Информация о дне", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
