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
        public decimal TransferBudget { get; set; }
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
        public decimal? AgentFee { get; set; }
        public bool IsActive { get; set; }

        public string SalaryDisplay => Salary.HasValue ? $"{Salary:N0} ₽/мес" : "—";
        public string AgentFeeDisplay => AgentFee.HasValue ? $"{AgentFee:N0} ₽" : "—";
        public string StatusDisplay
        {
            get
            {
                if (!IsActive) return "Завершён";
                if (EndDate.HasValue && EndDate.Value < DateTime.Today.AddMonths(3))
                    return $"Истекает через {(int)(EndDate.Value - DateTime.Today).TotalDays / 30} мес.";
                return "Активен";
            }
        }
        public string PeriodDisplay => EndDate.HasValue
            ? $"{StartDate:dd.MM.yyyy} — {EndDate:dd.MM.yyyy}"
            : $"с {StartDate:dd.MM.yyyy}";
    }

    public class SalaryPaymentItem
    {
        public int Id { get; set; }
        public string FullName { get; set; } = "";
        public string Role { get; set; } = "";
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string PaymentType { get; set; } = "salary";
        public bool IsPaid { get; set; }

        public string AmountDisplay => $"{Amount:N0} ₽";
        public string DateDisplay => PaymentDate.ToString("dd.MM.yyyy");
        public string TypeDisplay => PaymentType == "bonus" ? "Бонус" : "Оклад";
        public string StatusDisplay => IsPaid ? "Выплачено" : "Ожидается";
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
        public decimal TotalSalaries { get; set; }
        public decimal TotalBonuses { get; set; }
        public decimal TransfersIn { get; set; }
        public decimal TransfersOut { get; set; }
        public int Wins { get; set; }
        public int Draws { get; set; }
        public int Losses { get; set; }
        public int TablePosition { get; set; }

        public decimal TotalExpenses => TotalSalaries + TotalBonuses + TransfersIn;
        public decimal TotalExpensesDisplay => TotalExpenses;
        public string SalariesDisplay => $"{TotalSalaries:N0} ₽";
        public string BonusesDisplay => $"{TotalBonuses:N0} ₽";
        public string TransfersInDisplay => $"€ {TransfersIn:N0}";
        public string TransfersOutDisplay => $"€ {TransfersOut:N0}";
        public string ResultDisplay => $"{Wins}П / {Draws}Н / {Losses}П";
    }
    public static class FinanceService
    {
        public static async Task<BudgetSummary> GetBudgetSummaryAsync(int clubId)
        {
            var summary = new BudgetSummary();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            try
            {
                const string balSql = @"
SELECT COALESCE(SUM(CASE WHEN transaction_type='income'  THEN amount ELSE 0 END), 0)
     - COALESCE(SUM(CASE WHEN transaction_type='expense' THEN amount ELSE 0 END), 0) AS balance
FROM club_budget WHERE club_id = @cid";
                await using var cmd = new NpgsqlCommand(balSql, conn);
                cmd.Parameters.AddWithValue("cid", clubId);
                var val = await cmd.ExecuteScalarAsync();
                summary.TotalBalance = val is DBNull || val == null ? 0 : Convert.ToDecimal(val);
            }
            catch { }

            try
            {
                const string paySql = @"
SELECT COALESCE(SUM(pc.salary), 0) + COALESCE(SUM(cc.salary), 0)
FROM (SELECT salary FROM player_contracts WHERE club_id=@cid AND is_active=TRUE) pc,
     (SELECT salary FROM coach_contracts  WHERE club_id=@cid AND is_active=TRUE) cc";
                await using var cmd = new NpgsqlCommand(paySql, conn);
                cmd.Parameters.AddWithValue("cid", clubId);
                var val = await cmd.ExecuteScalarAsync();
                summary.PayrollMonthly = val is DBNull || val == null ? 0 : Convert.ToDecimal(val);
            }
            catch { }

            try
            {
                const string trSql = @"
SELECT COALESCE(SUM(fee),0) FROM transfers WHERE to_club_id=@cid AND transfer_date >= NOW() - INTERVAL '1 year'";
                await using var cmd = new NpgsqlCommand(trSql, conn);
                cmd.Parameters.AddWithValue("cid", clubId);
                var val = await cmd.ExecuteScalarAsync();
                summary.TransferBudget = val is DBNull || val == null ? 0 : Convert.ToDecimal(val);
            }
            catch { }

            try
            {
                const string flowSql = @"
SELECT DATE_TRUNC('month', transaction_date) AS month,
       COALESCE(SUM(CASE WHEN transaction_type='income'  THEN amount ELSE 0 END), 0) AS income,
       COALESCE(SUM(CASE WHEN transaction_type='expense' THEN amount ELSE 0 END), 0) AS expense
FROM club_budget
WHERE club_id=@cid AND transaction_date >= NOW() - INTERVAL '12 months'
GROUP BY month ORDER BY month";
                await using var cmd = new NpgsqlCommand(flowSql, conn);
                cmd.Parameters.AddWithValue("cid", clubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    summary.MonthlyFlow.Add((r.GetDateTime(0), Convert.ToDecimal(r.GetValue(1)), Convert.ToDecimal(r.GetValue(2))));
            }
            catch { }

            return summary;
        }

        public static async Task<List<FinanceContractItem>> GetPlayerContractsAsync(int clubId)
        {
            var result = new List<FinanceContractItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT pc.id, per.last_name||' '||per.first_name AS full_name,
       pos.full_name AS role,
       pc.join_date, pc.contract_end_date, pc.salary, pc.is_active,
       a.annual_fee AS agent_fee
FROM player_contracts pc
JOIN players pl ON pl.id = pc.player_id
JOIN persons per ON per.id = pl.person_id
JOIN positions pos ON pos.id = pc.main_position_id
LEFT JOIN agents a ON a.id = per.agent_id
WHERE pc.club_id = @cid
ORDER BY pc.is_active DESC, per.last_name";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("cid", clubId);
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
                        IsActive  = r.GetBoolean(6),
                        AgentFee  = r.IsDBNull(7) ? null : r.GetDecimal(7)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<FinanceContractItem>> GetCoachContractsAsync(int clubId)
        {
            var result = new List<FinanceContractItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT cc.id, per.last_name||' '||per.first_name AS full_name,
       cc.role::text,
       cc.join_date, cc.contract_end_date, cc.salary, cc.is_active,
       a.annual_fee AS agent_fee
FROM coach_contracts cc
JOIN coaches c ON c.id = cc.coach_id
JOIN persons per ON per.id = c.person_id
LEFT JOIN agents a ON a.id = per.agent_id
WHERE cc.club_id = @cid
ORDER BY cc.is_active DESC, per.last_name";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("cid", clubId);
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
                        IsActive  = r.GetBoolean(6),
                        AgentFee  = r.IsDBNull(7) ? null : r.GetDecimal(7)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<SalaryPaymentItem>> GetSalaryPaymentsAsync(int clubId)
        {
            var result = new List<SalaryPaymentItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT sp.id, per.last_name||' '||per.first_name AS full_name,
       'player' AS role,
       sp.amount, sp.payment_date, sp.payment_type::text, sp.is_paid
FROM salary_payments sp
JOIN players pl ON pl.id = sp.player_id
JOIN persons per ON per.id = pl.person_id
WHERE sp.club_id = @cid
ORDER BY sp.payment_date DESC";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("cid", clubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new SalaryPaymentItem
                    {
                        Id          = r.GetInt32(0),
                        FullName    = r.GetString(1),
                        Role        = r.GetString(2),
                        Amount      = r.GetDecimal(3),
                        PaymentDate = r.GetDateTime(4),
                        PaymentType = r.IsDBNull(5) ? "salary" : r.GetString(5),
                        IsPaid      = r.IsDBNull(6) ? false : r.GetBoolean(6)
                    });
            }
            catch { }
            return result;
        }

        public static async Task<List<PlayerValueItem>> GetAllPlayersWithValuesAsync(int clubId)
        {
            var result = new List<PlayerValueItem>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string playerSql = @"
SELECT pl.id, per.last_name||' '||per.first_name AS full_name
FROM player_contracts pc
JOIN players pl ON pl.id = pc.player_id
JOIN persons per ON per.id = pl.person_id
WHERE pc.club_id = @cid AND pc.is_active = TRUE
ORDER BY per.last_name";
            try
            {
                await using var cmd = new NpgsqlCommand(playerSql, conn);
                cmd.Parameters.AddWithValue("cid", clubId);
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

        public static async Task<List<SeasonReport>> GetSeasonReportsAsync(int clubId)
        {
            var result = new List<SeasonReport>();
            await using var conn = DatabaseService.GetConnection();
            await conn.OpenAsync();

            const string sql = @"
SELECT s.name AS season_name,
  COALESCE(SUM(CASE WHEN sp.payment_type='salary' THEN sp.amount ELSE 0 END), 0) AS salaries,
  COALESCE(SUM(CASE WHEN sp.payment_type='bonus'  THEN sp.amount ELSE 0 END), 0) AS bonuses
FROM seasons s
LEFT JOIN salary_payments sp ON sp.season_id = s.id AND sp.club_id = @cid
GROUP BY s.name, s.start_date
ORDER BY s.start_date DESC
LIMIT 5";
            try
            {
                await using var cmd = new NpgsqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("cid", clubId);
                await using var r = await cmd.ExecuteReaderAsync();
                while (await r.ReadAsync())
                    result.Add(new SeasonReport
                    {
                        SeasonName    = r.IsDBNull(0) ? "—" : r.GetString(0),
                        TotalSalaries = Convert.ToDecimal(r.GetValue(1)),
                        TotalBonuses  = Convert.ToDecimal(r.GetValue(2))
                    });
            }
            catch { }
            return result;
        }
    }
}
