using System;
using System.Collections.Generic;
using System.Linq;
using Npgsql;

namespace mod_pz;

public record Doctor(int Id, string Name, string Specialty);

public record Patient(int Id, string Name, int BirthYear);

public record Appointment(int Id, int DoctorId, int PatientId, DateTime Date, decimal Cost);

public sealed class ClinicRepository
{
    private readonly string _connectionString;

    public ClinicRepository(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public List<Doctor> GetDoctors() =>
        Query(
            "SELECT id, name, specialty FROM doctors",
            reader => new Doctor(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetString(2)));

    public List<Patient> GetPatients() =>
        Query(
            "SELECT id, name, birth_year FROM patients",
            reader => new Patient(
                reader.GetInt32(0),
                reader.GetString(1),
                reader.GetInt16(2)));

    public List<Appointment> GetAppointments() =>
        Query(
            "SELECT id, doctor_id, patient_id, appointment_date, cost FROM appointments",
            reader => new Appointment(
                reader.GetInt32(0),
                reader.GetInt32(1),
                reader.GetInt32(2),
                reader.GetDateTime(3),
                reader.IsDBNull(4) ? 0m : reader.GetDecimal(4)));

    private List<T> Query<T>(string sql, Func<NpgsqlDataReader, T> map)
    {
        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();

        using var command = new NpgsqlCommand(sql, connection);
        using var reader = command.ExecuteReader();

        var results = new List<T>();
        while (reader.Read())
        {
            results.Add(map(reader));
        }

        return results;
    }
}

public static class Program
{
    public static void Main()
    {
        var connectionString = Environment.GetEnvironmentVariable("HOSPITAL_CONNECTION_STRING");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set the HOSPITAL_CONNECTION_STRING environment variable to connect to the hospital database.");
        }

        var repository = new ClinicRepository(connectionString);
        var doctors = repository.GetDoctors();
        var patients = repository.GetPatients();
        var appointments = repository.GetAppointments();

        //1
        var selectedSpecialty = "Терапевт";
        var doctorsInSpecialty = doctors
            .Where(doctor => doctor.Specialty == selectedSpecialty)
            .Select(doctor => new
            {
                Doctor = doctor,
                PatientCount = appointments
                    .Where(appointment => appointment.DoctorId == doctor.Id)
                    .Select(appointment => appointment.PatientId)
                    .Distinct()
                    .Count()
            })
            .OrderByDescending(item => item.PatientCount)
            .ThenBy(item => item.Doctor.Name)
            .ToList();

        Console.WriteLine("1. Лікарі обраної спеціальності:");
        foreach (var item in doctorsInSpecialty)
        {
            Console.WriteLine($"{item.Doctor.Name}: пацієнтів — {item.PatientCount}");
        }

        // 2
        var visitsByRecentPatients = patients
            .Where(patient => patient.BirthYear > 1996)
            .ToDictionary(
                patient => patient.Id,
                patient => (
                    PatientName: patient.Name,
                    VisitCount: appointments.Count(appointment => appointment.PatientId == patient.Id)));

        Console.WriteLine("\n2. Пацієнти, народжені після 1996 року (словник):");
        foreach (var (patientId, details) in visitsByRecentPatients)
        {
            Console.WriteLine($"{patientId}: {details.PatientName}, візитів — {details.VisitCount}");
        }

        // 3
            var costStatistics = doctors
            .Select(doctor =>
            {
                var doctorAppointments = appointments
                    .Where(appointment => appointment.DoctorId == doctor.Id)
                    .ToList();

                return new
                {
                    Doctor = doctor,
                    Total = doctorAppointments.Sum(appointment => appointment.Cost),
                    Average = doctorAppointments.Count > 0
                        ? doctorAppointments.Average(appointment => appointment.Cost)
                        : (decimal?)null,
                    Minimum = doctorAppointments.Count > 0
                        ? doctorAppointments.Min(appointment => appointment.Cost)
                        : (decimal?)null,
                    Maximum = doctorAppointments.Count > 0
                        ? doctorAppointments.Max(appointment => appointment.Cost)
                        : (decimal?)null
                };
            })
            .ToList();

        Console.WriteLine("\n3. Вартість прийомів за лікарями:");
        foreach (var item in costStatistics)
        {
            Console.WriteLine(
                $"{item.Doctor.Name}: сума — {item.Total:F2}, середня — {item.Average?.ToString("F2") ?? "немає даних"}, " +
                $"мінімальна — {item.Minimum?.ToString("F2") ?? "немає даних"}, максимальна — {item.Maximum?.ToString("F2") ?? "немає даних"}");
        }

        // 4
        var allNames = doctors
            .Select(doctor => doctor.Name)
            .Concat(patients.Select(patient => patient.Name))
            .OrderBy(name => name, StringComparer.CurrentCulture)
            .ToList();

        Console.WriteLine("\n4. Алфавітний список імен:");
        Console.WriteLine(string.Join(Environment.NewLine, allNames));

        // 5
        var visitDateRanges = patients
            .Select(patient =>
            {
                var patientAppointments = appointments
                    .Where(appointment => appointment.PatientId == patient.Id)
                    .ToList();

                return new
                {
                    Patient = patient,
                    FirstVisit = patientAppointments.Count > 0
                        ? patientAppointments.Min(appointment => appointment.Date)
                        : (DateTime?)null,
                    LastVisit = patientAppointments.Count > 0
                        ? patientAppointments.Max(appointment => appointment.Date)
                        : (DateTime?)null
                };
            })
            .ToList();

        Console.WriteLine("\n5. Перший та останній візити пацієнтів:");
        foreach (var item in visitDateRanges)
        {
            Console.WriteLine(
                $"{item.Patient.Name}: перший — {item.FirstVisit?.ToString("dd.MM.yyyy") ?? "немає візитів"}, " +
                $"останній — {item.LastVisit?.ToString("dd.MM.yyyy") ?? "немає візитів"}");
        }

        // 6 
        var monthlyStatistics = appointments
            .GroupBy(appointment => new { appointment.Date.Year, appointment.Date.Month })
            .Select(group => new
            {
                group.Key.Year,
                group.Key.Month,
                AppointmentCount = group.Count(),
                Revenue = group.Sum(appointment => appointment.Cost)
            })
            .OrderByDescending(month => month.Revenue)
            .ThenBy(month => month.Year)
            .ThenBy(month => month.Month)
            .ToList();

        Console.WriteLine("\n6. Прийоми та дохід за місяцями:");
        foreach (var item in monthlyStatistics)
        {
            Console.WriteLine(
                $"{item.Year}-{item.Month:D2}: прийомів — {item.AppointmentCount}, сума — {item.Revenue:F2}");
        }

        // 7
        var therapistPatientIds = appointments
            .Where(appointment => doctors.Any(doctor =>
                doctor.Id == appointment.DoctorId && doctor.Specialty == "Терапевт"))
            .Select(appointment => appointment.PatientId)
            .ToHashSet();
        var surgeonPatientIds = appointments
            .Where(appointment => doctors.Any(doctor =>
                doctor.Id == appointment.DoctorId && doctor.Specialty == "Хірург"))
            .Select(appointment => appointment.PatientId)
            .ToHashSet();
        var ophthalmologistPatientIds = appointments
            .Where(appointment => doctors.Any(doctor =>
                doctor.Id == appointment.DoctorId && doctor.Specialty == "Офтальмолог"))
            .Select(appointment => appointment.PatientId)
            .ToHashSet();

        var patientsOfBothSpecialties = patients
            .Where(patient =>
                therapistPatientIds.Contains(patient.Id) &&
                surgeonPatientIds.Contains(patient.Id) &&
                !ophthalmologistPatientIds.Contains(patient.Id))
            .ToList();

        Console.WriteLine("\n7. Пацієнти терапевта й хірурга, але не офтальмолога:");
        foreach (var patient in patientsOfBothSpecialties)
        {
            Console.WriteLine(patient.Name);
        }

        // 8
        decimal p = 1000m;
        var expensiveAppointments = appointments
            .Where(appointment => appointment.Cost > p)
            .ToList();
        var expensiveAppointmentsTotal = expensiveAppointments.Sum(appointment => appointment.Cost);
        var expensiveAppointmentsText = string.Join(
            "; ",
            expensiveAppointments
                .Select(appointment =>
                {
                    var doctorName = doctors.First(doctor => doctor.Id == appointment.DoctorId).Name;
                    var patientName = patients.First(patient => patient.Id == appointment.PatientId).Name;
                    return $"{patientName} — {doctorName} — {appointment.Date:dd.MM.yyyy} — {appointment.Cost:F2}";
                })
                .Append($"Сума: {expensiveAppointmentsTotal:F2}"));

        Console.WriteLine($"\n8. Прийоми дорожчі за {p:F2}:");
        Console.WriteLine(expensiveAppointmentsText);
    }
}
