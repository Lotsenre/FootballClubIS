using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FootballClubIS.Models;
using Npgsql;

namespace FootballClubIS.Services
{
    public class BudgetSummary
    {
        public decimal TotalBalance { get; set; }
        public decimal PayrollMonthly { get; set; }
        public List<(string Label, decimal Amount)> ExpenseBreakdown { get; set; } = new();
        public List<(DateTime Date, decimal Income, decimal Expense)> MonthlyFlow { get; set; } = new();
    }

    public class FinanceContractItem
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "";
        public DateTime StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public decimal? Salary { get; set; }
        public bool IsActive { get; set; }

        public string SalaryDisplay => Salary.HasValue ? $"{Salary:N0} ₽/мес" : "—";
        public string StatusDisplay
        {
            get
            {
                if (!IsActive) return "Завершён";
                if (EndDate.HasValue && EndDate.Value < DateTime.Today.AddMonths(3))
                    return $"Истекает через {Math.Max(0, (int)(EndDate.Value - DateTime.Today).TotalDays / 30)} мес.";
                return "Активен";
            }
        }
        public string PeriodDisplay => EndDate.HasValue
            ? $"{StartDate:dd.MM.yyyy} — {EndDate:dd.MM.yyyy}"
            : $"с {StartDate:dd.MM.yyyy}";
        public string AgentFeeDisplay => "—";
    }

    public class SalaryPaymentItem
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "";
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string? SeasonName { get; set; }
        public bool IsPaid { get; set; } = true;

        public string AmountDisplay => $"{Amount:N0} ₽";
        public string DateDisplay => PaymentDate.ToString("dd.MM.yyyy");
        public string TypeDisplay => Role;
        public string StatusDisplay => IsPaid ? "Выплачено" : "Ожидание";
    }

    public class PlayerValueItem
    {
        public int PlayerId { get; set; }
        public string FullName { get; set; } = "";
        public List<(DateTime Date, decimal Value)> History { get; set; } = new();
        public decimal CurrentValue => History.Count > 0 ? History[^1].Value : 0;
        public string ValueDisplay => $"€ {CurrentValue / 1_000_000:F1}M";
    }

    public class SeasonReport
    {
        public string SeasonName { get; set; } = "";
        public decimal TotalPlayerSalaries { get; set; }
        public decimal TotalCoachSalaries { get; set; }
        public decimal TransfersIn { get; set; }
        public decimal TransfersOut { get; set; }
        public int Wins { get; set; }
        public int Draws { get; set; }
        public int Losses { get; set; }

        public decimal TotalExpenses => TotalPlayerSalaries + TotalCoachSalaries + TransfersIn;
        public string PlayerSalariesDisplay => $"{TotalPlayerSalaries:N0} ₽";
        public string CoachSalariesDisplay => $"{TotalCoachSalaries:N0} ₽";
        public string TransfersInDisplay => $"€ {TransfersIn:N0}";
        public string TransfersOutDisplay => $"€ {TransfersOut:N0}";
        public string ResultDisplay => $"{Wins}В / {Draws}Н / {Losses}П";
    }

    public static class FinanceService
    {
        private const int OurClubId = 1; // Локомотив Оскол

        public static async Task<BudgetSummary> GetBudgetSummaryAsync()
        {
            var summary = new BudgetSummary();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            // Balance from club_budget
            try
            {
                const string balSql = @"
SELECT COALESCE(SUM(CASE WHEN direction='income'  THEN amount ELSE 0 END), 0)
     - COALESCE(SUM(CASE WHEN direction='expense' THEN amount ELSE 0 END), 0) AS balance
FROM club_budget WHERE club_id = @cid";
                await using var cmd = new NpgsqlCommand(balSql, conn);
                cmd.Parameters.AddWithValue("cid", OurClubId);
                var val = await cmd.ExecuteScalarAsync();
                summary.TotalBalance = val is DBNull || val == null ? 0 : Convert.ToDecimal(val);
            }
            catch { }

            // Monthly payroll
            try
            {
                const string paySql = @"
SELECT
    (SELECT COALESCE(SUM(salary), 0) FROM player_contracts WHERE club_id=@cid AND is_active=TRUE) +
    (SELECT COALESCE(SUM(salary), 0) FROM coach_contracts  WHERE club_id=@cid AND is_active=TRUE)";
                await using var cmd = new NpgsqlCommand(paySql, conn);
                cmd.Parameters.AddWithValue("cid", OurClubId);
                var val = await cmd.ExecuteScalarAsync();
                summary.PayrollMonthly = val is DBNull || val == null ? 0 : Convert.ToDecimal(val);
            }
            catch { }

            // Expense breakdown by category
            try
            {
                const string catSql = @"
SELECT bc.name, COALESCE(SUM(cb.amount), 0)
FROM club_budget cb
JOIN budget_categories bc ON bc.id = cb.category_id
WHERE cb.club_id = @cid AND cb.direction = 'expense'
GROUP BY bc.name ORDER BY SUM(cb.amount) DESC";
                await using var cmd = new NpgsqlCommand(catSql, conn);
                cmd.Parameters.AddWithValue("cid", OurClubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    summary.ExpenseBreakdown.Add((r.GetString(0), Convert.ToDecimal(r.GetValue(1))));
            }
            catch { }

            // Monthly flow
            try
            {
                const string flowSql = @"
SELECT DATE_TRUNC('month', operation_date) AS month,
       COALESCE(SUM(CASE WHEN direction='income'  THEN amount ELSE 0 END), 0),
       COALESCE(SUM(CASE WHEN direction='expense' THEN amount ELSE 0 END), 0)
FROM club_budget
WHERE club_id=@cid AND operation_date >= NOW() - INTERVAL '12 months'
GROUP BY month ORDER BY month";
                await using var cmd = new NpgsqlCommand(flowSql, conn);
                cmd.Parameters.AddWithValue("cid", OurClubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    summary.MonthlyFlow.Add((r.GetDateTime(0), Convert.ToDecimal(r.GetValue(1)), Convert.ToDecimal(r.GetValue(2))));
            }
            catch { }

            return summary;
        }

        public static async Task<List<FinanceContractItem>> GetPlayerContractsAsync()
        {
            var result = new List<FinanceContractItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT pc.id, per.last_name||' '||per.first_name AS full_name,
       pos.full_name AS role,
       pc.join_date, pc.contract_end_date, pc.salary, pc.is_active
FROM player_contracts pc
JOIN players pl ON pl.id = pc.player_id
JOIN persons per ON per.id = pl.person_id
JOIN positions pos ON pos.id = pc.main_position_id
WHERE pc.club_id = @cid
ORDER BY pc.is_active DESC, per.last_name";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("cid", OurClubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new FinanceContractItem
                    {
                        Id        = r.GetInt32(0),
                        FullName  = r.GetString(1),
                        Role      = r.IsDBNull(2) ? "" : r.GetString(2),
                        StartDate = r.GetDateTime(3),
                        EndDate   = r.IsDBNull(4) ? null : r.GetDateTime(4),
                        Salary    = r.IsDBNull(5) ? null : r.GetDecimal(5),
                        IsActive  = r.GetBoolean(6)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<FinanceContractItem>> GetCoachContractsAsync()
        {
            var result = new List<FinanceContractItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT cc.id, per.last_name||' '||per.first_name AS full_name,
       cc.role::text,
       cc.join_date, cc.contract_end_date, cc.salary, cc.is_active
FROM coach_contracts cc
JOIN coaches c ON c.id = cc.coach_id
JOIN persons per ON per.id = c.person_id
WHERE cc.club_id = @cid
ORDER BY cc.is_active DESC, per.last_name";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("cid", OurClubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    var roleCode = r.IsDBNull(2) ? "" : r.GetString(2);
                    var roleDisplay = roleCode switch
                    {
                        "head_coach" => "Главный тренер",
                        "assistant" => "Ассистент",
                        "goalkeeper_coach" => "Тренер вратарей",
                        "fitness_coach" => "Тренер по физподготовке",
                        _ => roleCode
                    };
                    result.Add(new FinanceContractItem
                    {
                        Id        = r.GetInt32(0),
                        FullName  = r.GetString(1),
                        Role      = roleDisplay,
                        StartDate = r.GetDateTime(3),
                        EndDate   = r.IsDBNull(4) ? null : r.GetDateTime(4),
                        Salary    = r.IsDBNull(5) ? null : r.GetDecimal(5),
                        IsActive  = r.GetBoolean(6)
                    });
                }
            }
            catch { }
            return result;
        }

        public static async Task<List<SalaryPaymentItem>> GetSalaryPaymentsAsync()
        {
            var result = new List<SalaryPaymentItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            // Player salary payments
            try
            {
                const string pSql = @"
SELECT DISTINCT psp.id, per.last_name||' '||per.first_name, 'Игрок', psp.amount, psp.payment_date, s.name
FROM player_salary_payments psp
JOIN players pl ON pl.id = psp.player_id
JOIN persons per ON per.id = pl.person_id
JOIN player_contracts pc ON pc.player_id = pl.id AND pc.club_id = @cid AND pc.is_active = TRUE
LEFT JOIN seasons s ON s.id = psp.season_id
ORDER BY psp.payment_date DESC";
                await using var cmd = new NpgsqlCommand(pSql, conn);
                cmd.Parameters.AddWithValue("cid", OurClubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new SalaryPaymentItem
                    {
                        Id          = r.GetInt32(0),
                        FullName    = r.GetString(1),
                        Role        = r.GetString(2),
                        Amount      = r.GetDecimal(3),
                        PaymentDate = r.GetDateTime(4),
                        SeasonName  = r.IsDBNull(5) ? null : r.GetString(5)
                    });
            }
            catch { }

            // Coach salary payments
            try
            {
                const string cSql = @"
SELECT DISTINCT csp.id, per.last_name||' '||per.first_name, 'Тренер', csp.amount, csp.payment_date, s.name
FROM coach_salary_payments csp
JOIN coaches c ON c.id = csp.coach_id
JOIN persons per ON per.id = c.person_id
JOIN coach_contracts cc ON cc.coach_id = c.id AND cc.club_id = @cid AND cc.is_active = TRUE
LEFT JOIN seasons s ON s.id = csp.season_id
ORDER BY csp.payment_date DESC";
                await using var cmd = new NpgsqlCommand(cSql, conn);
                cmd.Parameters.AddWithValue("cid", OurClubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new SalaryPaymentItem
                    {
                        Id          = r.GetInt32(0),
                        FullName    = r.GetString(1),
                        Role        = r.GetString(2),
                        Amount      = r.GetDecimal(3),
                        PaymentDate = r.GetDateTime(4),
                        SeasonName  = r.IsDBNull(5) ? null : r.GetString(5)
                    });
            }
            catch { }

            // Sort all by date
            result.Sort((a, b) => b.PaymentDate.CompareTo(a.PaymentDate));
            return result;
        }

        public static async Task<List<PlayerValueItem>> GetAllPlayersWithValuesAsync()
        {
            var result = new List<PlayerValueItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string playerSql = @"
SELECT pl.id, per.last_name||' '||per.first_name
FROM player_contracts pc
JOIN players pl ON pl.id = pc.player_id
JOIN persons per ON per.id = pl.person_id
WHERE pc.club_id = @cid AND pc.is_active = TRUE
ORDER BY per.last_name";
            try
            {
                await using var cmd = new NpgsqlCommand(playerSql, conn);
                cmd.Parameters.AddWithValue("cid", OurClubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new PlayerValueItem { PlayerId = r.GetInt32(0), FullName = r.GetString(1) });
            }
            catch { return result; }

            foreach (var p in result)
            {
                try
                {
                    const string valSql = @"SELECT value_eur, valuation_date FROM player_market_values WHERE player_id=@pid ORDER BY valuation_date ASC";
                    await using var cmd = new NpgsqlCommand(valSql, conn);
                    cmd.Parameters.AddWithValue("pid", p.PlayerId);
                    await using var r = await cmd.ExecuteReaderAsync();
                    while (await r.ReadAsync())
                        p.History.Add((r.GetDateTime(1), r.GetDecimal(0)));
                }
                catch { }
            }
            return result;
        }

        public static async Task<List<SeasonReport>> GetSeasonReportsAsync()
        {
            var result = new List<SeasonReport>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            try
            {
                const string sql = @"
SELECT s.id, s.name,
  (SELECT COALESCE(SUM(amount),0) FROM player_salary_payments WHERE season_id=s.id),
  (SELECT COALESCE(SUM(amount),0) FROM coach_salary_payments csp
     JOIN coaches co ON co.id=csp.coach_id
     JOIN coach_contracts ccon ON ccon.coach_id=co.id AND ccon.club_id=@cid AND ccon.is_active=TRUE
     WHERE csp.season_id=s.id),
  (SELECT COALESCE(SUM(transfer_fee),0) FROM transfers WHERE direction='in' AND season_id=s.id),
  (SELECT COALESCE(SUM(transfer_fee),0) FROM transfers WHERE direction='out' AND season_id=s.id)
FROM seasons s ORDER BY s.start_date DESC LIMIT 5";
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("cid", OurClubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                {
                    var seasonId = r.GetInt32(0);
                    var report = new SeasonReport
                    {
                        SeasonName         = r.GetString(1),
                        TotalPlayerSalaries= Convert.ToDecimal(r.GetValue(2)),
                        TotalCoachSalaries = Convert.ToDecimal(r.GetValue(3)),
                        TransfersIn        = Convert.ToDecimal(r.GetValue(4)),
                        TransfersOut       = Convert.ToDecimal(r.GetValue(5))
                    };
                    result.Add(report);
                }
            }
            catch { }

            // Add match results per season
            foreach (var report in result)
            {
                try
                {
                    const string matchSql = @"
SELECT
  SUM(CASE WHEN (m.home_club_id=@cid AND m.home_score>m.away_score) OR (m.away_club_id=@cid AND m.away_score>m.home_score) THEN 1 ELSE 0 END),
  SUM(CASE WHEN m.home_score=m.away_score THEN 1 ELSE 0 END),
  SUM(CASE WHEN (m.home_club_id=@cid AND m.home_score<m.away_score) OR (m.away_club_id=@cid AND m.away_score<m.home_score) THEN 1 ELSE 0 END)
FROM matches m
JOIN tournament_seasons ts ON ts.id=m.tournament_season_id
JOIN seasons s ON s.id=ts.season_id
WHERE (m.home_club_id=@cid OR m.away_club_id=@cid) AND m.status='finished' AND s.name=@sn";
                    await using var cmd = new NpgsqlCommand(matchSql, conn);
                    cmd.Parameters.AddWithValue("cid", OurClubId);
                    cmd.Parameters.AddWithValue("sn", report.SeasonName);
                    await using var r = await cmd.ExecuteReaderAsync();
                    if (await r.ReadAsync())
                    {
                        report.Wins   = r.IsDBNull(0) ? 0 : Convert.ToInt32(r.GetValue(0));
                        report.Draws  = r.IsDBNull(1) ? 0 : Convert.ToInt32(r.GetValue(1));
                        report.Losses = r.IsDBNull(2) ? 0 : Convert.ToInt32(r.GetValue(2));
                    }
                }
                catch { }
            }
            return result;
        }
    }
}
