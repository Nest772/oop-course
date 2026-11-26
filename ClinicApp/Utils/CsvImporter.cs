using System;
using System.Globalization;
using System.IO;
using ClinicApp.Enums;
using ClinicApp.Models;

namespace ClinicApp.Utils;

public class CsvImporter
{
    public ImportResult ImportPatients(Clinic clinic, string filePath)
    {
        ImportResult result = new ImportResult();

        if (clinic == null)
        {
            throw new ArgumentNullException(nameof(clinic));
        }

        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            result.AddError(0, "Файл не знайдено.");
            return result;
        }

        try
        {
            using StreamReader reader = new StreamReader(filePath);

            string? line;
            int lineNumber = 0;
            bool isFirstLine = true;

            while ((line = reader.ReadLine()) != null)
            {
                lineNumber++;

                if (isFirstLine)
                {
                    isFirstLine = false;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                try
                {
                    string[] parts = line.Split(',');

                    if (parts.Length != 5)
                    {
                        throw new FormatException(
                            $"Рядок має {parts.Length} поле замість 5.");
                    }

                    string firstName = parts[0].Trim();
                    string lastName = parts[1].Trim();
                    string dateText = parts[2].Trim();
                    string bloodText = parts[3].Trim();
                    string phone = parts[4].Trim();

                    if (string.IsNullOrWhiteSpace(firstName))
                    {
                        throw new ArgumentException(
                            "Ім'я не може бути порожнім.");
                    }

                    if (string.IsNullOrWhiteSpace(lastName))
                    {
                        throw new ArgumentException(
                            "Прізвище не може бути порожнім.");
                    }

                    DateTime dateOfBirth;

                    try
                    {
                        dateOfBirth = DateTime.ParseExact(
                            dateText,
                            "dd.MM.yyyy",
                            CultureInfo.InvariantCulture);
                    }
                    catch (FormatException)
                    {
                        throw new FormatException(
                            "Некоректна дата народження. Використовуйте dd.MM.yyyy.");
                    }

                    BloodType bloodType;

                    try
                    {
                        bloodType = (BloodType)Enum.Parse(
                            typeof(BloodType), bloodText);

                        if (!Enum.IsDefined(typeof(BloodType), bloodType))
                        {
                            throw new ArgumentException();
                        }
                    }
                    catch (ArgumentException)
                    {
                        throw new ArgumentException(
                            $"Невідома група крові: {bloodText}.");
                    }

                    if (string.IsNullOrWhiteSpace(phone))
                    {
                        throw new ArgumentException(
                            "Телефон не може бути порожнім.");
                    }

                    Patient patient = new Patient(
                        firstName,
                        lastName,
                        dateOfBirth,
                        bloodType,
                        phone);

                    clinic.Patients.Add(patient);

                    result.AddSuccess();
                }
                catch (Exception ex)
                {
                  
                    result.AddError(lineNumber, ex.Message);
                }
            }
        }
        catch (Exception ex)
        {
            result.AddError(0, $"Не вдалося прочитати файл: {ex.Message}");
        }

        return result;
    }
}