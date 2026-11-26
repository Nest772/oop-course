using System;
using System.Globalization;
using System.IO;
using System.Text;
using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Utils;

public class SessionManager
{
    private readonly string _sessionPath;

    public SessionManager(string sessionPath = "session.dat")
    {
        _sessionPath = sessionPath;
    }

    public bool Exists()
    {
        return File.Exists(_sessionPath);
    }

    public void Save(Clinic clinic)
    {
        Patient[] patients = clinic.Patients.GetAll();

        string? directory = Path.GetDirectoryName(
            Path.GetFullPath(_sessionPath));

        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        using StreamWriter writer = new StreamWriter(
            _sessionPath, false, Encoding.UTF8);

        writer.WriteLine("[PATIENTS]");

        for (int i = 0; i < patients.Length; i++)
        {
            Patient p = patients[i];

            writer.WriteLine(
                $"{p.FirstName},{p.LastName}," +
                $"{p.DateOfBirth:dd.MM.yyyy}," +
                $"{p.BloodType},{p.Phone}");
        }

        writer.WriteLine("[END]");
    }

    public int Load(Clinic clinic)
    {
        if (!Exists())
        {
            return 0;
        }

        int loadedCount = 0;
        string currentSection = "";

        using StreamReader reader = new StreamReader(_sessionPath);

        string? line;

        while ((line = reader.ReadLine()) != null)
        {
            line = line.Trim();

            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            if (line.StartsWith("["))
            {
                currentSection = line;

                if (currentSection == "[END]")
                {
                    break;
                }

                continue;
            }

            if (currentSection != "[PATIENTS]")
            {
                continue;
            }

            try
            {
                string[] parts = line.Split(',');

                if (parts.Length != 5)
                {
                    continue;
                }

                string firstName = parts[0].Trim();
                string lastName = parts[1].Trim();
                string dateText = parts[2].Trim();
                string bloodText = parts[3].Trim();
                string phone = parts[4].Trim();

                DateTime dateOfBirth = DateTime.ParseExact(
                    dateText,
                    "dd.MM.yyyy",
                    CultureInfo.InvariantCulture);

                BloodType bloodType = (BloodType)Enum.Parse(
                    typeof(BloodType), bloodText);

                if (!Enum.IsDefined(typeof(BloodType), bloodType))
                {
                    continue;
                }

                Patient[] existingPatients = clinic.Patients.GetAll();

                bool alreadyExists = false;

                for (int i = 0; i < existingPatients.Length; i++)
                {
                    Patient existing = existingPatients[i];

                    if (string.Equals(
                            existing.FirstName,
                            firstName,
                            StringComparison.OrdinalIgnoreCase)
                        &&
                        string.Equals(
                            existing.LastName,
                            lastName,
                            StringComparison.OrdinalIgnoreCase)
                        &&
                        existing.DateOfBirth.Date == dateOfBirth.Date)
                    {
                        alreadyExists = true;
                        break;
                    }
                }

                if (alreadyExists)
                {
                    continue;
                }

                Patient patient = new Patient(
                    firstName,
                    lastName,
                    dateOfBirth,
                    bloodType,
                    phone);

                clinic.Patients.Add(patient);

                loadedCount++;
            }
            catch (Exception)
            {
                continue;
            }
        }

        return loadedCount;
    }
}