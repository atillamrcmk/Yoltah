using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Yoltah.Domain;

namespace Yoltah.Infrastructure;

public sealed partial class YoltahApp
{
    public async Task SeedSyntheticVolumeAsync(int personnel, int duties, int calculations, CancellationToken cancellationToken)
    {
        Require(Permissions.CanEditPersonnel);
        if (personnel < 1 || duties < personnel || calculations < duties)
            throw new YoltahException("YLT-OLCUM-001", "Hacim sayıları personel ≤ görev ≤ hesap sırasında olmalıdır.");
        await using var db = Create();
        var connection = (SqliteConnection)db.Database.GetDbConnection();
        if (connection.State != System.Data.ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);
        await using var tx = await connection.BeginTransactionAsync(cancellationToken);
        var user = Session!.UserId;
        var now = DateTime.Now.ToString("o");
        await using (var person = connection.CreateCommand())
        {
            person.Transaction = (SqliteTransaction)tx;
            person.CommandText = "INSERT INTO Personnel (FirstName, LastName, RegistryNumber, Title, Statute, IsExternalSecurity, DepartmentName, KadroDerecesi, AylikDerecesi, Kademe, EkGosterge, GorevYeri, MemuriyetMahalli, StartDate, IsActive, IsSample, UpdatedAt) VALUES ('Sentetik', $last, $sicil, 'Memur', 0, 0, 'Ölçüm', 8, 8, 1, 0, 'Yer', 'Mahal', '2020-01-01', 1, 1, $now);";
            var last = person.Parameters.Add("$last", SqliteType.Text);
            var sicil = person.Parameters.Add("$sicil", SqliteType.Text);
            person.Parameters.AddWithValue("$now", now);
            for (var i = 0; i < personnel; i++)
            {
                last.Value = "Hacim" + i;
                sicil.Value = "HACIM-" + i.ToString("D6");
                await person.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        long firstPerson = Convert.ToInt64(await Scalar(connection, (SqliteTransaction)tx, "SELECT MIN(Id) FROM Personnel WHERE RegistryNumber LIKE 'HACIM-%'", cancellationToken));
        var perDuty = Math.Max(1, calculations / duties);
        await using (var duty = connection.CreateCommand())
        {
            duty.Transaction = (SqliteTransaction)tx;
            duty.CommandText = "INSERT INTO DutyAssignments (Number, Module, Kind, AssignmentDate, Reason, Origin, Province, District, Place, InsideMahalli, MahalliVerified, Departure, ReturnAt, OfficialVehicle, PriorDays, PriorConfirmed, WorkKey, Notes, Inspection, State, CreatedBy, CreatedAt) VALUES ($no, 0, 0, '2026-03-02', 'Ölçüm', 'Merkez', 'Ankara', 'Çankaya', 'Yer', 0, 1, '2026-03-02T08:00:00', '2026-03-02T21:00:00', 1, 0, 1, 'ANKARA|ÇANKAYA|ÖLÇÜM', NULL, 0, 3, $user, $now); SELECT last_insert_rowid();";
            var number = duty.Parameters.Add("$no", SqliteType.Text);
            duty.Parameters.AddWithValue("$user", user);
            duty.Parameters.AddWithValue("$now", now);
            await using var participant = connection.CreateCommand();
            participant.Transaction = (SqliteTransaction)tx;
            participant.CommandText = "INSERT INTO DutyParticipants (DutyId, PersonnelId, SnapshotJson, AdvanceKurus) VALUES ($duty, $person, '{}', 0); SELECT last_insert_rowid();";
            var dutyId = participant.Parameters.Add("$duty", SqliteType.Integer);
            var personId = participant.Parameters.Add("$person", SqliteType.Integer);
            await using var calc = connection.CreateCommand();
            calc.Transaction = (SqliteTransaction)tx;
            calc.CommandText = "INSERT INTO AllowanceCalculations (ParticipantId, PermanentId, SupersedesId, Version, CalculatedAt, TariffVersion, RuleSetVersion, Verification, IsDefinitive, State, TotalKurus, AdvanceKurus, PayableKurus, RefundKurus, ResultJson) VALUES ($participant, NULL, NULL, 1, $now, 'H-2026.1', '6245-2026.1', 0, 1, 3, 56667, 0, 56667, 0, '{}');";
            var participantId = calc.Parameters.Add("$participant", SqliteType.Integer);
            calc.Parameters.AddWithValue("$now", now);
            for (var i = 0; i < duties; i++)
            {
                number.Value = "HACIM-" + i;
                var id = Convert.ToInt64(await duty.ExecuteScalarAsync(cancellationToken));
                dutyId.Value = id;
                personId.Value = firstPerson + (i % personnel);
                var pid = Convert.ToInt64(await participant.ExecuteScalarAsync(cancellationToken));
                participantId.Value = pid;
                for (var c = 0; c < perDuty && i * perDuty + c < calculations; c++)
                    await calc.ExecuteNonQueryAsync(cancellationToken);
            }
        }
        await tx.CommitAsync(cancellationToken);
    }

    private static async Task<object?> Scalar(SqliteConnection connection, SqliteTransaction tx, string sql, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = sql;
        return await command.ExecuteScalarAsync(cancellationToken);
    }
}
