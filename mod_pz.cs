using System;
using System.Collections.Generic;
using System.Linq;

namespace mod_pz;

public sealed class Doctor
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public required string Specialty { get; init; }
}

public sealed class Patient
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public DateTime DateOfBirth { get; init; }
}

public sealed class Appointment
{
    public int Id { get; init; }
    public required Doctor Doctor { get; init; }
    public required Patient Patient { get; init; }
    public DateTime DateTime { get; init; }
    public decimal Cost { get; init; }
}

public static class Program
{
    public static void Main()
    {
        var doctors = new List<Doctor>
        {
            new() { Id = 1, Name = "Dr. Smith", Specialty = "Cardiology" },
            new() { Id = 2, Name = "Dr. Johnson", Specialty = "Dermatology" },
            new() { Id = 3, Name = "Dr. Williams", Specialty = "Pediatrics" }
        };

        var patients = new List<Patient>
        {
            new() { Id = 1, Name = "Alice", DateOfBirth = new DateTime(1990, 5, 15) },
            new() { Id = 2, Name = "Bob", DateOfBirth = new DateTime(1985, 8, 20) },
            new() { Id = 3, Name = "Charlie", DateOfBirth = new DateTime(2000, 12, 10) }
        };

        var appointments = new List<Appointment>
        {
            new() { Id = 1, Doctor = doctors[0], Patient = patients[0], DateTime = new DateTime(2023, 6, 1, 10, 0, 0), Cost = 100m },
            new() { Id = 2, Doctor = doctors[1], Patient = patients[1], DateTime = new DateTime(2023, 6, 2, 14, 30, 0), Cost = 150m },
            new() { Id = 3, Doctor = doctors[2], Patient = patients[2], DateTime = new DateTime(2023, 6, 3, 9, 15, 0), Cost = 200m }
        };

        //1

        var specialties = doctors
            .Select(doctor => doctor.Specialty)
            .Distinct(StringComparer.OrdinalIgnoreCase);

        foreach (var specialty in specialties)
        {
           var doctorsInSpecialty = doctors
                .Where(doctor => string.Equals(doctor.Specialty, specialty, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(doctor => appointments.Count(appointment => appointment.Doctor.Id == doctor.Id))
                .OrderBy(doctor => doctor.Name);
        }


        //2
        
        //3
        foreach (var doctor in doctors)
        {
            var doctorAppointmentsCost = appointments
                .Where(appointment => appointment.Doctor.Id == doctor.Id)
                .Average(appointment => appointment.Cost);

            var doctorAppointmentsMax = appointments
                .Where(appointment => appointment.Doctor.Id == doctor.Id)
                .Max(appointment => appointment.Cost);

            var doctorAppointmentsMin = appointments
                .Where(appointment => appointment.Doctor.Id == doctor.Id)
                .Min(appointment => appointment.Cost); 
        }
    }
}
