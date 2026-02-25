using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using FootballClubIS.Helpers;
using FootballClubIS.Models;
using FootballClubIS.Services;
using Npgsql;

namespace FootballClubIS.ViewModels
{
    public class LineupPlayerItem : BaseViewModel
    {
        public int    PlayerId    { get; set; }
        public string FullName    { get; set; } = "";
        public string? Position   { get; set; }
        public int?   ShirtNumber { get; set; }
        public string? PhotoPath  { get; set; }

        // Unavailability: "injured", "suspended", or null
        public string? UnavailableReason { get; set; }
        public bool IsAvailable => string.IsNullOrEmpty(UnavailableReason);

        private bool _isStarter;
        public bool IsStarter
        {
            get => _isStarter;
            set => SetProperty(ref _isStarter, value);
        }

        private bool _isSubstitute;
        public bool IsSubstitute
        {
            get => _isSubstitute;
            set => SetProperty(ref _isSubstitute, value);
        }

        public string NumberDisplay => ShirtNumber.HasValue ? $"#{ShirtNumber}" : "#";
        public string UnavailableIcon => UnavailableReason switch
        {
            "suspended" => "🟥",
            "injured"   => "❌",
            _           => ""
        };
    }

    public class MatchLineupViewModel : BaseViewModel
    {
        private int _matchId;
        private int _clubId;
        private bool _isLoading = true;
        private bool _isSaving;
        private string _matchTitle = "";

        public string MatchTitle
        {
            get => _matchTitle;
            set => SetProperty(ref _matchTitle, value);
        }

        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        public bool IsSaving
        {
            get => _isSaving;
            set => SetProperty(ref _isSaving, value);
        }

        public ObservableCollection<LineupPlayerItem> Players { get; } = new();

        public int StarterCount => Players.Count(p => p.IsStarter);
        public int SubstituteCount => Players.Count(p => p.IsSubstitute);

        public ICommand SaveCommand { get; }

        public MatchLineupViewModel()
        {
            SaveCommand = new RelayCommand(async _ => await SaveAsync(),
                _ => !IsSaving);
        }

        public async Task LoadAsync(int matchId, int clubId, string matchTitle)
        {
            _matchId  = matchId;
            _clubId   = clubId;
            MatchTitle = matchTitle;
            IsLoading = true;
            try
            {
                var players = await CoachDataService.GetClubPlayersAsync(clubId);
                Players.Clear();
                foreach (var p in players)
                {
                    Players.Add(new LineupPlayerItem
                    {
                        PlayerId          = p.PlayerId,
                        FullName          = p.FullName,
                        Position          = p.PositionCode,
                        ShirtNumber       = p.ShirtNumber,
                        PhotoPath         = p.PhotoPath,
                        UnavailableReason = p.UnavailableReason
                    });
                }

                // Load existing lineup if any
                await LoadExistingLineupAsync();
            }
            catch { }
            finally { IsLoading = false; }
        }

        private async Task LoadExistingLineupAsync()
        {
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();
            const string sql = @"
SELECT player_id, is_starting FROM match_lineups
WHERE match_id = @mid";
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("mid", _matchId);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                var pid = r.GetInt32(0);
                var isStart = r.GetBoolean(1);
                var item = Players.FirstOrDefault(p => p.PlayerId == pid);
                if (item != null)
                {
                    item.IsStarter    = isStart;
                    item.IsSubstitute = !isStart;
                }
            }
        }

        private async Task SaveAsync()
        {
            IsSaving = true;
            try
            {
                await using var conn = DatabaseService.GetConnection();
                await conn.OpenAsync();
                await using var tx = await conn.BeginTransactionAsync();

                const string del = "DELETE FROM match_lineups WHERE match_id = @mid";
                await using (var cmd = new NpgsqlCommand(del, conn, tx))
                {
                    cmd.Parameters.AddWithValue("mid", _matchId);
                    await cmd.ExecuteNonQueryAsync();
                }

                const string ins = @"
INSERT INTO match_lineups (match_id, player_id, is_starting)
VALUES (@mid, @pid, @start)";
                foreach (var p in Players.Where(x => x.IsStarter || x.IsSubstitute))
                {
                    await using var cmd = new NpgsqlCommand(ins, conn, tx);
                    cmd.Parameters.AddWithValue("mid",   _matchId);
                    cmd.Parameters.AddWithValue("pid",   p.PlayerId);
                    cmd.Parameters.AddWithValue("start", p.IsStarter);
                    await cmd.ExecuteNonQueryAsync();
                }

                await tx.CommitAsync();
            }
            catch { }
            finally { IsSaving = false; }
        }
    }
}
