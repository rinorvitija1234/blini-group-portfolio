using StudentSkillsChallenge.Core;

namespace StudentSkillsChallenge.App;

public sealed class MainForm : Form
{
    private readonly ChallengeService _service;
    private readonly Label _summaryLabel = new();
    private readonly DataGridView _participantsGrid = CreateGrid();
    private readonly DataGridView _teamsGrid = CreateGrid();
    private readonly DataGridView _eventsGrid = CreateGrid();
    private readonly DataGridView _registrationsGrid = CreateGrid();
    private readonly DataGridView _individualRankingGrid = CreateGrid();
    private readonly DataGridView _teamRankingGrid = CreateGrid();
    private readonly ComboBox _registrationEvent = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ComboBox _registrationCompetitor = new() { DropDownStyle = ComboBoxStyle.DropDownList };

    public MainForm(ChallengeService service)
    {
        _service = service;
        Text = "Student Skills Challenge - Sistemi i Pikëve";
        MinimumSize = new Size(1000, 680);
        Size = new Size(1180, 760);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);
        BuildInterface();
        RefreshEverything();
    }

    private void BuildInterface()
    {
        var heading = new Label
        {
            Text = "Student Skills Challenge",
            Dock = DockStyle.Top,
            Height = 62,
            Padding = new Padding(18, 15, 0, 0),
            Font = new Font("Segoe UI", 20F, FontStyle.Bold),
            ForeColor = Color.FromArgb(23, 54, 93)
        };

        var tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6) };
        tabs.TabPages.Add(BuildSummaryTab());
        tabs.TabPages.Add(BuildParticipantsTab());
        tabs.TabPages.Add(BuildTeamsTab());
        tabs.TabPages.Add(BuildEventsTab());
        tabs.TabPages.Add(BuildResultsTab());
        tabs.TabPages.Add(BuildRankingsTab());

        Controls.Add(tabs);
        Controls.Add(heading);
    }

    private TabPage BuildSummaryTab()
    {
        var page = NewPage("Përmbledhje");
        _summaryLabel.Dock = DockStyle.Top;
        _summaryLabel.Height = 130;
        _summaryLabel.Font = new Font("Segoe UI", 15F, FontStyle.Bold);
        _summaryLabel.ForeColor = Color.FromArgb(23, 54, 93);

        var rules = new Label
        {
            AutoSize = true,
            Text =
                "Rregullat kryesore\n\n" +
                "• Maksimumi 4 ekipe me nga 5 anëtarë.\n" +
                "• Maksimumi 20 konkurrentë individualë dhe 5 aktivitete.\n" +
                "• Pikët: 10, 8, 6, 4, 2; pozitat e tjera marrin 1 pikë.\n" +
                "• Barazimet lejohen dhe marrin pikët e së njëjtës pozitë.\n" +
                "• Konkurrenti 'vetëm një aktivitet' nuk regjistrohet dy herë."
        };
        var demoButton = Button("Shto të dhëna demo", (_, _) =>
            RunAction(_service.AddDemoData, "Të dhënat demo u shtuan."));

        var panel = Stack();
        panel.Controls.Add(_summaryLabel);
        panel.Controls.Add(rules);
        panel.Controls.Add(demoButton);
        page.Controls.Add(panel);
        return page;
    }

    private TabPage BuildParticipantsTab()
    {
        var page = NewPage("Pjesëmarrësit");
        var name = Input(220);
        var type = EnumCombo<ParticipantType>();
        var singleEvent = new CheckBox { Text = "Vetëm një aktivitet", AutoSize = true };
        var add = Button("Shto", (_, _) => RunAction(
            () =>
            {
                _service.AddParticipant(name.Text, (ParticipantType)type.SelectedItem!, singleEvent.Checked);
                name.Clear();
            },
            "Pjesëmarrësi u shtua."));
        var delete = Button("Fshi të zgjedhurin", (_, _) => RunAction(
            () => _service.DeleteParticipant(SelectedId(_participantsGrid)),
            "Pjesëmarrësi u fshi."));

        var form = FormRow(Label("Emri"), name, Label("Lloji"), type, singleEvent, add, delete);
        page.Controls.Add(_participantsGrid);
        page.Controls.Add(form);
        return page;
    }

    private TabPage BuildTeamsTab()
    {
        var page = NewPage("Ekipet");
        var teamName = Input(210);
        var addTeam = Button("Krijo ekip", (_, _) => RunAction(
            () =>
            {
                _service.AddTeam(teamName.Text);
                teamName.Clear();
            },
            "Ekipi u krijua."));
        var member = new ComboBox { Width = 210, DropDownStyle = ComboBoxStyle.DropDownList };
        var team = new ComboBox { Width = 180, DropDownStyle = ComboBoxStyle.DropDownList };
        var assign = Button("Cakto anëtarin", (_, _) => RunAction(
            () => _service.AssignMember(
                ((NamedItem)member.SelectedItem!).Id,
                ((NamedItem)team.SelectedItem!).Id),
            "Anëtari u caktua."));
        var delete = Button("Fshi ekipin", (_, _) => RunAction(
            () => _service.DeleteTeam(SelectedId(_teamsGrid)),
            "Ekipi u fshi."));

        _teamsGrid.Tag = new TeamControls(member, team);
        var form = FormRow(
            Label("Emri"), teamName, addTeam,
            Label("Anëtari"), member,
            Label("Ekipi"), team,
            assign, delete);
        page.Controls.Add(_teamsGrid);
        page.Controls.Add(form);
        return page;
    }

    private TabPage BuildEventsTab()
    {
        var page = NewPage("Aktivitetet");
        var name = Input(220);
        var category = EnumCombo<EventCategory>();
        var type = EnumCombo<EventType>();
        var add = Button("Shto", (_, _) => RunAction(
            () =>
            {
                _service.AddEvent(
                    name.Text,
                    (EventCategory)category.SelectedItem!,
                    (EventType)type.SelectedItem!);
                name.Clear();
            },
            "Aktiviteti u shtua."));
        var delete = Button("Fshi aktivitetin", (_, _) => RunAction(
            () => _service.DeleteEvent(SelectedId(_eventsGrid)),
            "Aktiviteti u fshi."));

        var form = FormRow(
            Label("Emri"), name,
            Label("Kategoria"), category,
            Label("Lloji"), type,
            add, delete);
        page.Controls.Add(_eventsGrid);
        page.Controls.Add(form);
        return page;
    }

    private TabPage BuildResultsTab()
    {
        var page = NewPage("Rezultatet");
        _registrationEvent.Width = 230;
        _registrationCompetitor.Width = 230;
        _registrationEvent.SelectedIndexChanged += (_, _) => RefreshCompetitors();

        var register = Button("Regjistro", (_, _) => RunAction(
            () => _service.RegisterCompetitor(
                ((EventItem)_registrationEvent.SelectedItem!).Id,
                ((NamedItem)_registrationCompetitor.SelectedItem!).Id),
            "Konkurrenti u regjistrua."));

        var rank = new NumericUpDown { Minimum = 1, Maximum = 100, Width = 70 };
        var notes = Input(250);
        var saveResult = Button("Ruaj rezultatin", (_, _) => RunAction(
            () => _service.RecordResult(
                SelectedId(_registrationsGrid),
                decimal.ToInt32(rank.Value),
                notes.Text),
            "Rezultati u ruajt."));
        var delete = Button("Fshi regjistrimin", (_, _) => RunAction(
            () => _service.DeleteRegistration(SelectedId(_registrationsGrid)),
            "Regjistrimi u fshi."));

        var forms = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 92,
            AutoScroll = true,
            Padding = new Padding(4)
        };
        foreach (var control in new Control[]
        {
            Label("Aktiviteti"), _registrationEvent,
            Label("Konkurrenti"), _registrationCompetitor, register,
            Label("Pozita"), rank, Label("Shënime"), notes, saveResult, delete
        })
        {
            forms.Controls.Add(control);
        }

        page.Controls.Add(_registrationsGrid);
        page.Controls.Add(forms);
        return page;
    }

    private TabPage BuildRankingsTab()
    {
        var page = NewPage("Renditja");
        var export = Button("Eksporto CSV", (_, _) =>
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "CSV (*.csv)|*.csv",
                FileName = "renditja.csv"
            };
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                RunAction(
                    () => _service.ExportLeaderboards(dialog.FileName),
                    "Renditja u eksportua.");
            }
        });
        export.Dock = DockStyle.Top;

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 550
        };
        split.Panel1.Controls.Add(_individualRankingGrid);
        split.Panel2.Controls.Add(_teamRankingGrid);
        page.Controls.Add(split);
        page.Controls.Add(export);
        return page;
    }

    private void RefreshEverything()
    {
        var statistics = _service.GetStatistics();
        _summaryLabel.Text =
            $"Individë: {statistics["Individuals"]}     " +
            $"Anëtarë ekipesh: {statistics["TeamMembers"]}     " +
            $"Ekipe: {statistics["Teams"]}\n" +
            $"Aktivitete: {statistics["Events"]}     " +
            $"Rezultate të regjistruara: {statistics["Results"]}";

        Bind(_participantsGrid, _service.Participants.Select(item => new
        {
            item.Id,
            Emri = item.Name,
            Lloji = item.Type,
            VetemNjeAktivitet = item.SingleEventOnly ? "Po" : "Jo",
            Ekipi = item.TeamId is null
                ? "-"
                : _service.Teams.First(team => team.Id == item.TeamId).Name
        }));

        Bind(_teamsGrid, _service.Teams.Select(item => new
        {
            item.Id,
            Ekipi = item.Name,
            Anetare = _service.Participants.Count(participant => participant.TeamId == item.Id)
        }));

        Bind(_eventsGrid, _service.Events.Select(item => new
        {
            item.Id,
            Aktiviteti = item.Name,
            Kategoria = item.Category,
            Lloji = item.Type
        }));

        if (_teamsGrid.Tag is TeamControls controls)
        {
            SetComboItems(
                controls.Member,
                _service.Participants
                    .Where(item => item.Type == ParticipantType.TeamMember && item.TeamId is null)
                    .Select(item => new NamedItem(item.Id, item.Name)));
            SetComboItems(
                controls.Team,
                _service.Teams.Select(item => new NamedItem(item.Id, item.Name)));
        }

        var selectedEvent = _registrationEvent.SelectedItem as EventItem;
        SetComboItems(
            _registrationEvent,
            _service.Events.Select(item => new EventItem(item.Id, item.Name, item.Type)));
        if (selectedEvent is not null)
        {
            SelectById(_registrationEvent, selectedEvent.Id);
        }
        RefreshCompetitors();
        RefreshRegistrations();
        Bind(_individualRankingGrid, _service.GetLeaderboard(EventType.Individual));
        Bind(_teamRankingGrid, _service.GetLeaderboard(EventType.Team));
    }

    private void RefreshCompetitors()
    {
        if (_registrationEvent.SelectedItem is not EventItem selectedEvent)
        {
            _registrationCompetitor.DataSource = null;
            RefreshRegistrations();
            return;
        }

        var competitors = selectedEvent.Type == EventType.Individual
            ? _service.Participants
                .Where(item => item.Type == ParticipantType.Individual)
                .Select(item => new NamedItem(item.Id, item.Name))
            : _service.Teams.Select(item => new NamedItem(item.Id, item.Name));
        SetComboItems(_registrationCompetitor, competitors);
        RefreshRegistrations();
    }

    private void RefreshRegistrations()
    {
        var eventId = (_registrationEvent.SelectedItem as EventItem)?.Id;
        Bind(_registrationsGrid, _service.GetRegistrations(eventId));
    }

    private void RunAction(Action action, string successMessage)
    {
        try
        {
            action();
            RefreshEverything();
            MessageBox.Show(successMessage, "Sukses", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (ChallengeException exception)
        {
            MessageBox.Show(exception.Message, "Gabim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Ndodhi një gabim i papritur:\n{exception.Message}",
                "Gabim",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }

    private static TabPage NewPage(string title) =>
        new(title) { Padding = new Padding(12), BackColor = Color.White };

    private static FlowLayoutPanel Stack() =>
        new()
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(10)
        };

    private static FlowLayoutPanel FormRow(params Control[] controls)
    {
        var row = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 58,
            Padding = new Padding(4),
            AutoScroll = true
        };
        row.Controls.AddRange(controls);
        return row;
    }

    private static Label Label(string text) =>
        new()
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(3, 7, 0, 0)
        };

    private static TextBox Input(int width) => new() { Width = width };

    private static Button Button(string text, EventHandler click)
    {
        var button = new Button
        {
            Text = text,
            AutoSize = true,
            BackColor = Color.FromArgb(46, 116, 181),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        button.Click += click;
        return button;
    }

    private static ComboBox EnumCombo<T>() where T : struct, Enum
    {
        var combo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 145,
            DataSource = Enum.GetValues<T>()
        };
        return combo;
    }

    private static DataGridView CreateGrid() =>
        new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = Color.White
        };

    private static void Bind<T>(DataGridView grid, IEnumerable<T> rows)
    {
        grid.DataSource = rows.ToList();
        if (grid.Columns.Contains("Id"))
        {
            grid.Columns["Id"]!.Visible = false;
        }
    }

    private static Guid SelectedId(DataGridView grid)
    {
        if (grid.CurrentRow?.DataBoundItem is null)
        {
            throw new ChallengeException("Zgjidh një rresht fillimisht.");
        }

        var property = grid.CurrentRow.DataBoundItem.GetType().GetProperty("Id");
        if (property?.GetValue(grid.CurrentRow.DataBoundItem) is Guid id)
        {
            return id;
        }

        throw new ChallengeException("Rreshti i zgjedhur nuk është i vlefshëm.");
    }

    private static void SetComboItems<T>(ComboBox combo, IEnumerable<T> items)
    {
        combo.DataSource = null;
        combo.DataSource = items.ToList();
    }

    private static void SelectById(ComboBox combo, Guid id)
    {
        for (var index = 0; index < combo.Items.Count; index++)
        {
            if (combo.Items[index] is EventItem item && item.Id == id)
            {
                combo.SelectedIndex = index;
                return;
            }
        }
    }

    private sealed record NamedItem(Guid Id, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record EventItem(Guid Id, string Name, EventType Type)
    {
        public override string ToString() => Name;
    }

    private sealed record TeamControls(ComboBox Member, ComboBox Team);
}
