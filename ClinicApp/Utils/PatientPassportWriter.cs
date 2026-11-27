using System;
using System.Globalization;
using System.IO;
using System.Text;
using ClinicApp.Events;
using ClinicApp.Models;

namespace ClinicApp.Utils;

public class PatientPassportWriter
{
    private readonly Clinic _clinic;
    private readonly string _directory;

    public PatientPassportWriter(Clinic clinic, string directory = "patients")
    {
        _clinic = clinic ?? throw new ArgumentNullException(nameof(clinic));
        _directory = directory;
        Directory.CreateDirectory(_directory);
    }

    public void OnPatientAdded(object? sender, PatientEventArgs e) =>
        WritePassport(e.PatientId);

    public void OnAppointmentCompleted(object? sender, AppointmentEventArgs e) =>
        WritePassport(e.PatientId);

    public void OnPlanCompleted(object? sender, TreatmentPlanEventArgs e) =>
        WritePassport(e.PatientId);

    private void WritePassport(int patientId)
    {
        Patient? patient = _clinic.Patients.FindById(patientId);
        if (patient == null)
        {
            return;
        }

        string filePath = Path.Combine(_directory, $"passport_{patient.Id}.txt");

        using (StreamWriter writer = new StreamWriter(filePath, append: false, Encoding.UTF8))
        {
            writer.WriteLine($"=== Паспорт пацієнта #{patient.Id} ===");
            writer.WriteLine($"Згенеровано: {DateTime.Now:dd.MM.yyyy HH:mm}");
            writer.WriteLine($"Ім'я: {patient.FullName}");
            writer.WriteLine($"Дата народження: {patient.DateOfBirth:dd.MM.yyyy} ({FormatAge(patient.Age)})");
            writer.WriteLine($"Група крові: {patient.BloodType}   Телефон: {patient.Phone}");

            MedicalRecord[] records = _clinic.MedicalRecords.GetByPatient(patient.Id);

            writer.WriteLine("-- Діагнози --");
            bool hasDiagnoses = false;
            for (int i = 0; i < records.Length; i++)
            {
                if (records[i] is Diagnosis diagnosis)
                {
                    writer.WriteLine(diagnosis);
                    hasDiagnoses = true;
                }
            }
            if (!hasDiagnoses)
            {
                writer.WriteLine("Немає.");
            }

            writer.WriteLine("-- Аналізи --");
            bool hasLabResults = false;
            for (int i = 0; i < records.Length; i++)
            {
                if (records[i] is LabResult labResult)
                {
                    writer.WriteLine(labResult);
                    hasLabResults = true;
                }
            }
            if (!hasLabResults)
            {
                writer.WriteLine("Немає.");
            }

            writer.WriteLine("-- Рецепти --");
            bool hasPrescriptions = false;
            for (int i = 0; i < records.Length; i++)
            {
                if (records[i] is Prescription prescription)
                {
                    writer.WriteLine(prescription);
                    hasPrescriptions = true;
                }
            }
            if (!hasPrescriptions)
            {
                writer.WriteLine("Немає.");
            }

            writer.WriteLine("-- Записи --");
            Appointment[] appointments = _clinic.Appointments.GetByPatient(patient.Id);
            if (appointments.Length == 0)
            {
                writer.WriteLine("Немає.");
            }
            else
            {
                for (int i = 0; i < appointments.Length; i++)
                {
                    Appointment appt = appointments[i];
                    string cost = appt.GetCost().ToString("F2", CultureInfo.InvariantCulture);
                    writer.WriteLine($"[{appt.Id}] {appt.GetDescription()} | {appt.ScheduledAt:dd.MM.yyyy HH:mm} | {appt.Status} | {cost} грн");
                }
            }

            writer.WriteLine("-- Плани лікування --");
            TreatmentPlan[] plans = _clinic.TreatmentPlans.GetByPatient(patient.Id);
            if (plans.Length == 0)
            {
                writer.WriteLine("Немає.");
            }
            else
            {
                for (int i = 0; i < plans.Length; i++)
                {
                    TreatmentPlan plan = plans[i];
                    writer.WriteLine($"[{plan.Id}] {plan.Diagnosis} | {plan.DurationDays} днів | {plan.Status}");
                }
            }

            decimal debt = _clinic.Billing.GetPatientDebt(patient.Id);
            writer.WriteLine($"Заборгованість: {debt.ToString("F2", CultureInfo.InvariantCulture)} грн");
        }
    }

    private static string FormatAge(int age)
    {
        int lastTwo = age % 100;
        int lastOne = age % 10;

        if (lastTwo >= 11 && lastTwo <= 14)
        {
            return $"{age} років";
        }

        if (lastOne == 1)
        {
            return $"{age} рік";
        }

        if (lastOne >= 2 && lastOne <= 4)
        {
            return $"{age} роки";
        }

        return $"{age} років";
    }
}