using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using ClinicApp.Models;

namespace ClinicApp.Utils;

public class ClinicExporter
{
    private readonly Clinic _clinic;
    private readonly string _baseDir;

    public ClinicExporter(Clinic clinic, string baseDir = "reports")
    {
        _clinic = clinic ?? throw new ArgumentNullException(nameof(clinic));
        _baseDir = baseDir;
    }

    private string CreateReportDirectory(DateTime date)
    {
        string dateFolder = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        string directory = Path.Combine(_baseDir, dateFolder);

        Directory.CreateDirectory(directory);

        return directory;
    }

    private void WriteHeader(StreamWriter writer, string title, DateTime date)
    {
        writer.WriteLine($"=== {title} ===");
        writer.WriteLine($"Згенеровано: {date:dd.MM.yyyy HH:mm}");
        writer.WriteLine(new string('-', 40));
    }

    private void WriteFooter(StreamWriter writer, int count)
    {
        writer.WriteLine(new string('-', 40));
        writer.WriteLine($"Всього: {count}");
    }

    private static string GetPropertyText(object item, params string[] propertyNames)
    {
        foreach (string propertyName in propertyNames)
        {
            PropertyInfo? property = item.GetType().GetProperty(propertyName);

            if (property != null)
            {
                object? value = property.GetValue(item);

                if (value != null)
                {
                    return value.ToString() ?? "-";
                }
            }
        }

        return "-";
    }

    private static string FormatBloodType(string bloodType)
    {
        return bloodType switch
        {
            "APositive" => "A+",
            "ANegative" => "A-",
            "BPositive" => "B+",
            "BNegative" => "B-",
            "ABPositive" => "AB+",
            "ABNegative" => "AB-",
            "OPositive" => "O+",
            "ONegative" => "O-",
            _ => bloodType
        };
    }

    private static string FormatAge(string ageText)
    {
        if (!int.TryParse(ageText, out int age))
        {
            return $"{ageText} років";
        }

        int lastTwoDigits = age % 100;
        int lastDigit = age % 10;

        if (lastTwoDigits >= 11 && lastTwoDigits <= 14)
        {
            return $"{age} років";
        }

        if (lastDigit == 1)
        {
            return $"{age} рік";
        }

        if (lastDigit >= 2 && lastDigit <= 4)
        {
            return $"{age} роки";
        }

        return $"{age} років";
    }

    public string ExportPatients()
    {
        DateTime date = DateTime.Now;
        string directory = CreateReportDirectory(date);
        string path = Path.Combine(directory, "patients.txt");

        Patient[] patients = _clinic.Patients.GetAll();

        using StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8);

        WriteHeader(writer, "Пацієнти — звіт", date);

        for (int i = 0; i < patients.Length; i++)
        {
            Patient patient = patients[i];

            string age = GetPropertyText(patient, "Age");
            string bloodType = FormatBloodType(GetPropertyText(patient, "BloodType"));
            string phone = GetPropertyText(patient, "Phone", "PhoneNumber");

            writer.WriteLine(
                $"[{i + 1,3}] {patient.FullName} | {FormatAge(age)} | {bloodType} | {phone}"
            );
        }

        WriteFooter(writer, patients.Length);

        return path;
    }

    public string ExportAppointments()
    {
        DateTime date = DateTime.Now;
        string directory = CreateReportDirectory(date);
        string path = Path.Combine(directory, "appointments.txt");

        Appointment[] appointments = _clinic.Appointments.GetAll();

        using StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8);

        WriteHeader(writer, "Записи на прийом — звіт", date);

        for (int i = 0; i < appointments.Length; i++)
        {
            writer.WriteLine(
                $"[{i + 1,3}] {appointments[i].GetDescription()}"
            );
        }

        WriteFooter(writer, appointments.Length);

        return path;
    }

    public string ExportBilling()
    {
        DateTime date = DateTime.Now;
        string directory = CreateReportDirectory(date);
        string path = Path.Combine(directory, "billing.txt");

        var unpaid = _clinic.Billing.GetAllUnpaid();
        decimal totalDebt = _clinic.Billing.GetTotalDebt();

        using StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8);

        WriteHeader(writer, "Неоплачені записи — звіт", date);

        for (int i = 0; i < unpaid.Length; i++)
        {
            string description;

            if (unpaid[i] is Appointment appointment)
            {
                description = appointment.GetDescription();
            }
            else
            {
                description = unpaid[i].ToString() ?? "Невідомий запис";
            }

            string amount = GetPropertyText(
                unpaid[i],
                "Amount",
                "TotalAmount",
                "Price"
            );

            writer.WriteLine(
                $"[{i + 1,3}] {description} | Сума: {amount} грн"
            );
        }

        writer.WriteLine(new string('-', 40));
        writer.WriteLine($"Неоплачених записів: {unpaid.Length}");
        writer.WriteLine(
            $"Загальний борг клініки: {totalDebt.ToString("F2", CultureInfo.InvariantCulture)} грн"
        );

        return path;
    }

    public string ExportTreatmentPlans()
    {
        DateTime date = DateTime.Now;
        string directory = CreateReportDirectory(date);
        string path = Path.Combine(directory, "treatment_plans.txt");

        TreatmentPlan[] plans = _clinic.TreatmentPlans.GetAll();

        using StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8);

        WriteHeader(writer, "Плани лікування — звіт", date);

        for (int i = 0; i < plans.Length; i++)
        {
            TreatmentPlan plan = plans[i];

            writer.WriteLine(
                $"[{i + 1,3}] План #{plan.Id} | Пацієнт #{plan.PatientId} | " +
                $"Діагноз: {plan.Diagnosis} | Тривалість: {plan.DurationDays} дн. | " +
                $"Статус: {plan.Status}"
            );
        }

        WriteFooter(writer, plans.Length);

        return path;
    }

    public string[] ExportAll()
    {
        string[] paths = new string[4];

        paths[0] = ExportPatients();
        paths[1] = ExportAppointments();
        paths[2] = ExportBilling();
        paths[3] = ExportTreatmentPlans();

        return paths;
    }
}