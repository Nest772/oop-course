using System;
using System.Collections.Generic;
using System.Globalization;
using ClinicApp.Comparators;
using ClinicApp.Events;
using ClinicApp.Extensions;
using ClinicApp.Interfaces;
using ClinicApp.Managers;
using ClinicApp.Models;
using ClinicApp.Utils;

namespace ClinicApp;

public class Program
{
    public static void Main(string[] args)
    {
        Clinic clinic = new Clinic("Амбулаторія №1");

        clinic.Appointments.AppointmentBooked += OnAppointmentBookedConsole;

        DateTime tomorrow = DateTime.Today.AddDays(1);

        clinic.Appointments.Book(1, 1, tomorrow.AddHours(10));
        clinic.Appointments.BookUrgent(2, 2, tomorrow.AddHours(11), "біль у грудях");
        clinic.Appointments.BookSpecialist(3, 3, tomorrow.AddHours(12), "кардіологія", 60);

        UrgentAppointment urgentAppt = new UrgentAppointment(1, 1, tomorrow.AddHours(10), "тест");
        Appointment baseAppt = urgentAppt;

        Console.WriteLine("== new vs override ==");
        Console.WriteLine($"Через Appointment:       {baseAppt.GetDescription()} | пріоритет {baseAppt.GetPriority()}");
        Console.WriteLine($"Через UrgentAppointment: {urgentAppt.GetDescription()} | пріоритет {urgentAppt.GetPriority()}");
        Console.WriteLine();
        if (clinic.Session.Exists())
{
    Console.Write(
        "Знайдено збережену сесію. Завантажити? (y/n): ");

    string answer = Console.ReadLine() ?? "";

    if (answer.Trim().Equals(
        "y", StringComparison.OrdinalIgnoreCase))
    {
        int loaded = clinic.Session.Load(clinic);

        Console.WriteLine(
            $"Завантажено {loaded} пацієнтів.");
    }
}

        while (true)
        {
            ShowMainMenu();
            Console.Write("Оберіть розділ: ");
            string input = Console.ReadLine() ?? "";

            if (!int.TryParse(input, out int choice))
            {
                continue;
            }

            if (choice == 0)
            {
                clinic.Tracker.PrintSummary();
                clinic.Tracker.SaveSummary();

                Console.Write("Зберегти сесію? (y/n): ");

                string answer = Console.ReadLine() ?? "";

                if (answer.Trim().Equals(
                    "y", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        clinic.Session.Save(clinic);

                        Console.WriteLine("Сесію збережено.");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine(
                            $"Помилка збереження сесії: {ex.Message}");
                    }
                }

                Console.WriteLine("Завершення роботи.");
                break;
            }

            switch (choice)
            {
                case 1:
                    PatientsMenu(clinic);
                    break;
                case 2:
                    DoctorsMenu(clinic);
                    break;
                case 3:
                    AppointmentsMenu(clinic);
                    break;
                case 4:
                    MedicalRecordsMenu(clinic);
                    break;
                case 5:
                    BillingMenu(clinic);
                    break;
                case 6:
                    WaitingRoomMenu(clinic);
                    break;
                case 7:
                    clinic.GenerateReport();
                    break;
                case 8:
                    AnalyticsMenu(clinic);
                    break;
                case 9:
                    TreatmentPlansMenu(clinic);
                    break;
                case 10:
                    FilesMenu(clinic);
                    break;
                case 11:
                    ReportsMenu(clinic);
                    break;
                case 12:
                    FunctionalMenu(clinic);
                    break;
            }
        }
    }

private static void OnAppointmentBookedConsole(object? sender, AppointmentEventArgs e) =>
        Console.WriteLine($"[EVENT] Запис #{e.AppointmentId} створено: пацієнт #{e.PatientId} → лікар #{e.DoctorId}, {e.ScheduledAt:dd.MM.yyyy HH:mm}");

    private static void ShowMainMenu()
    {
        Console.WriteLine("╔══════════════════════════════════════════════╗");
        Console.WriteLine("║                 МЕДИЧНА КЛІНІКА              ║");
        Console.WriteLine("╠══════════════════════════════════════════════╣");
        Console.WriteLine("║  1. Пацієнти        — реєстрація, пошук      ║");
        Console.WriteLine("║  2. Лікарі          — персонал, розклад      ║");
        Console.WriteLine("║  3. Записи          — прийоми, скасування    ║");
        Console.WriteLine("║  4. Медична картка  — діагнози, рецепти      ║");
        Console.WriteLine("║  5. Рахунки         — оплата, борги          ║");
        Console.WriteLine("║  6. Черга           — очікування, прийом     ║");
        Console.WriteLine("║  7. Звіт            — загальна статистика    ║");
        Console.WriteLine("║  8. Аналітика       — рейтинги, виручка      ║");
        Console.WriteLine("║  9. Плани лікування — рефлексія, атрибути    ║");
        Console.WriteLine("║ 10. Файли           — журнал подій (лог)     ║");
        Console.WriteLine("║ 11. Звіти           — групування, топ-N      ║");
        Console.WriteLine("║ 12. Фільтри         — Func, Action, Pipeline ║");
        Console.WriteLine("║  0. Вийти                                    ║");
        Console.WriteLine("╚══════════════════════════════════════════════╝");
    }

private static void FunctionalMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Фільтри ─────────────────────");
            Console.WriteLine("  1. Неоплачені прийоми і загальна сума");
            Console.WriteLine("  2. Майбутні записи дорожчі за N грн");
            Console.WriteLine("  3. Повнолітні пацієнти");
            Console.WriteLine("  4. Лікарі з хоч одним записом");
            Console.WriteLine("  5. Термінові і майбутні");
            Console.WriteLine("  6. Термінові або прострочені");
            Console.WriteLine("  7. Дві дії над кожним записом");
            Console.WriteLine("  8. Повний пайплайн: фільтр → дія");
            Console.WriteLine("  0. Назад");
            Console.Write("Оберіть: ");

            string input = Console.ReadLine() ?? "";
            if (!int.TryParse(input, out int choice))
            {
                continue;
            }

            if (choice == 0)
            {
                break;
            }

            switch (choice)
            {
                case 1:
                {
                    Appointment[] unpaid = clinic.Appointments.GetAll().Unpaid().ToArray();
                    if (unpaid.Length == 0)
                    {
                        Console.WriteLine("Неоплачених прийомів немає.");
                    }
                    else
                    {
                        foreach (Appointment appt in unpaid)
                        {
                            Console.WriteLine(appt);
                        }
                    }

                    decimal total = unpaid.TotalCost();
                    Console.WriteLine($"Загальна сума: {total.ToString("F2", CultureInfo.InvariantCulture)} грн");
                    break;
                }

                case 2:
                {
                    Console.Write("Поріг, грн: ");
                    string thresholdInput = (Console.ReadLine() ?? "").Replace(',', '.');
                    if (!decimal.TryParse(thresholdInput, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal minCost) || minCost < 0)
                    {
                        Console.WriteLine("Некоректна сума.");
                        break;
                    }

                    Appointment[] expensive = clinic.Appointments.GetAll()
                        .Upcoming()
                        .CostAbove(minCost)
                        .ToArray();

                    if (expensive.Length == 0)
                    {
                        Console.WriteLine("Майбутніх записів дорожчих за вказаний поріг не знайдено.");
                    }
                    else
                    {
                        foreach (Appointment appt in expensive)
                        {
                            Console.WriteLine(appt);
                        }
                    }
                    break;
                }

                case 3:
                {
                    Patient[] adults = clinic.Patients.GetAll().Adults().ToArray();
                    if (adults.Length == 0)
                    {
                        Console.WriteLine("Повнолітніх пацієнтів не знайдено.");
                    }
                    else
                    {
                        foreach (Patient patient in adults)
                        {
                            Console.WriteLine(patient);
                        }
                    }
                    break;
                }

                case 4:
                {
                    Doctor[] busyDoctors = clinic.Doctors.GetAll()
                        .WithAppointments(clinic.Appointments.GetAll())
                        .ToArray();

                    if (busyDoctors.Length == 0)
                    {
                        Console.WriteLine("Лікарів із записами не знайдено.");
                    }
                    else
                    {
                        foreach (Doctor doctor in busyDoctors)
                        {
                            Console.WriteLine(doctor);
                        }
                    }
                    break;
                }

                case 5:
                {
                    AppointmentFilter filter = new AppointmentFilter();
                    Appointment[] result = filter
                        .Add(a => a is UrgentAppointment)
                        .And(a => a.IsUpcoming)
                        .Apply(clinic.Appointments.GetAll())
                        .ToArray();

                    if (result.Length == 0)
                    {
                        Console.WriteLine("Термінових майбутніх записів не знайдено.");
                    }
                    else
                    {
                        foreach (Appointment appt in result)
                        {
                            Console.WriteLine(appt);
                        }
                    }
                    break;
                }

                case 6:
                {
                    AppointmentFilter filter = new AppointmentFilter();
                    Appointment[] result = filter
                        .Add(a => a is UrgentAppointment)
                        .Or(a => a.ScheduledAt < DateTime.Now && !a.IsCancelled && !a.IsPaid)
                        .Apply(clinic.Appointments.GetAll())
                        .ToArray();

                    if (result.Length == 0)
                    {
                        Console.WriteLine("Термінових або прострочених записів не знайдено.");
                    }
                    else
                    {
                        foreach (Appointment appt in result)
                        {
                            Console.WriteLine(appt);
                        }
                    }
                    break;
                }

                case 7:
                {
                    Appointment[] allAppointments = clinic.Appointments.GetAll();
                    if (allAppointments.Length == 0)
                    {
                        Console.WriteLine("Записів немає.");
                        break;
                    }

                    AppointmentProcessor processor = new AppointmentProcessor()
                        .Combine(
                            a => Console.WriteLine(a),
                            a => clinic.Logger.LogInfo($"Оброблено запис #{a.Id}: {a.GetDescription()}")
                        );

                    processor.Execute(allAppointments);
                    break;
                }

                case 8:
                {
                    clinic.Pipeline.Reset();

                    int count = clinic.Pipeline
                        .Filter(a => !a.IsPaid && !a.IsCancelled)
                        .Filter(a => a.IsUpcoming)
                        .Then(a => Console.WriteLine(a))
                        .Execute(clinic.Appointments.GetAll());

                    Console.WriteLine($"Оброблено: {count} записів.");
                    break;
                }
            }
        }
    }

private static void ReportsMenu(Clinic clinic)
{
    while (true)
    {
        Console.WriteLine("\n── Звіти ───────────────────────");
        Console.WriteLine("  1. Спеціальності");
        Console.WriteLine("  2. Найзавантаженіший лікар");
        Console.WriteLine("  3. Пацієнти з кількома візитами");
        Console.WriteLine("  4. Топ-3 лікарів за виручкою");
        Console.WriteLine("  5. Чи є термінові записи");
        Console.WriteLine("  6. Активні спеціальності");
        Console.WriteLine("  7. Виручка по місяцях");
        Console.WriteLine("  0. Назад");
        Console.Write("Оберіть: ");

        string input = Console.ReadLine() ?? "";
        if (!int.TryParse(input, out int choice))
        {
            continue;
        }

        if (choice == 0)
        {
            break;
        }

        switch (choice)
        {
            case 1:
            {
                var reports = clinic.Reports.GetSpecialityStats().ToList();
                if (reports.Count == 0)
                {
                    Console.WriteLine("Даних для відображення немає.");
                }
                else
                {
                    foreach (var report in reports)
                    {
                        Console.WriteLine(report);
                    }
                }
                break;
            }
            case 2:
            {
                string? busiestDoctor = clinic.Reports.FindBusiestDoctorName();
                Console.WriteLine(busiestDoctor ?? "немає лікарів");
                break;
            }
            case 3:
            {
                Console.Write("Мінімальна кількість візитів: ");
                if (!int.TryParse(Console.ReadLine(), out int minVisits) || minVisits < 1)
                {
                    Console.WriteLine("Некоректна кількість візитів.");
                    break;
                }

                var patients = clinic.Reports.GetPatientsWithMultipleVisits(minVisits).ToList();
                if (patients.Count == 0)
                {
                    Console.WriteLine("Пацієнтів із такою кількістю візитів не знайдено.");
                }
                else
                {
                    foreach (string name in patients)
                    {
                        Console.WriteLine(name);
                    }
                }
                break;
            }
            case 4:
            {
                var topEarners = clinic.Reports.GetTopEarners(3).ToList();
                if (topEarners.Count == 0)
                {
                    Console.WriteLine("Даних про лікарів немає.");
                }
                else
                {
                    for (int i = 0; i < topEarners.Count; i++)
                    {
                        DoctorStats doc = topEarners[i];
                        Console.WriteLine($"  {i + 1}. {doc.FullName} — {doc.TotalRevenue.ToString("F2", CultureInfo.InvariantCulture)} грн");
                    }
                }
                break;
            }
            case 5:
            {
                bool hasUrgent = clinic.Reports.HasAnyUrgentAppointments();
                Console.WriteLine(hasUrgent ? "Так" : "Ні");
                break;
            }
            case 6:
            {
                var specialities = clinic.Reports.GetActiveSpecialities().ToList();
                if (specialities.Count == 0)
                {
                    Console.WriteLine("Активних спеціальностей немає.");
                }
                else
                {
                    foreach (var spec in specialities)
                    {
                        Console.WriteLine(ClinicFormatter.FormatSpeciality(spec));
                    }
                }
                break;
            }
            case 7:
            {
                var monthly = clinic.Reports.GetMonthlyRevenue().ToList();
                if (monthly.Count == 0)
                {
                    Console.WriteLine("Даних про виручку немає.");
                }
                else
                {
                    foreach (var item in monthly)
                    {
                        Console.WriteLine($"{item.Year}/{item.Month.ToString("D2")} — {item.Total.ToString("F2", CultureInfo.InvariantCulture)} грн");
                    }
                }
                break;
            }
        }
    }
}

   private static void FilesMenu(Clinic clinic)
{
    while (true)
    {
        Console.WriteLine("\n── Файли ───────────────────────");
        Console.WriteLine("  1. Останні рядки лога");
        Console.WriteLine("  2. Очистити лог");
        Console.WriteLine("  3. Експортувати всі звіти");
        Console.WriteLine("  4. Імпорт пацієнтів з CSV");
        Console.WriteLine("  0. Назад");
        Console.Write("Оберіть: ");

        string input = Console.ReadLine() ?? "";

        if (!int.TryParse(input, out int choice))
        {
            continue;
        }

        if (choice == 0)
        {
            break;
        }

        switch (choice)
        {
            case 1:
            {
                Console.Write("Скільки останніх рядків показати (N): ");

                if (!int.TryParse(Console.ReadLine(), out int n) || n <= 0)
                {
                    Console.WriteLine("Некоректна кількість рядків.");
                    clinic.Logger.LogWarning(
                        "Помилка введення: некоректна кількість рядків лога.");
                    break;
                }

                string[] lines = clinic.Logger.GetLastLines(n);

                if (lines.Length == 0)
                {
                    Console.WriteLine("Лог порожній або файл ще не створено.");
                }
                else
                {
                    for (int i = 0; i < lines.Length; i++)
                    {
                        Console.WriteLine(lines[i]);
                    }
                }

                break;
            }

            case 2:
            {
                clinic.Logger.Clear();
                Console.WriteLine("Лог очищено.");
                break;
            }

            case 3:
            {
                try
                {
                    string[] paths = clinic.Exporter.ExportAll();

                    Console.WriteLine("\nУсі звіти успішно створено:");

                    for (int i = 0; i < paths.Length; i++)
                    {
                        Console.WriteLine($"{i + 1}. {paths[i]}");
                    }

                    clinic.Logger.LogInfo(
                        "Створено всі чотири текстові звіти.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Помилка експорту: {ex.Message}");
                }

                break;
            }

            case 4:
            {
                Console.Write("Введіть шлях до CSV-файлу: ");

                string filePath = Console.ReadLine() ?? "";

                CsvImporter importer = new CsvImporter();

                ImportResult result = importer.ImportPatients(
                    clinic, filePath);

                result.Print();

                if (result.Imported > 0)
                {
                    clinic.Logger.LogInfo(
                        $"Імпортовано пацієнтів: {result.Imported}");
                }

                break;
            }
        }
    }
}
    private static void TreatmentPlansMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Плани лікування ────────────────────");
            Console.WriteLine("  1. Показати всі плани");
            Console.WriteLine("  2. Додати план лікування");
            Console.WriteLine("  3. Плани пацієнта");
            Console.WriteLine("  4. Активувати план");
            Console.WriteLine("  5. Завершити план");
            Console.WriteLine("  6. Скасувати план");
            Console.WriteLine("  7. Інформація про тип TreatmentPlan");
            Console.WriteLine("  0. Назад");
            Console.Write("Оберіть: ");

            string input = Console.ReadLine() ?? "";
            if (!int.TryParse(input, out int choice))
            {
                continue;
            }

            if (choice == 0)
            {
                break;
            }

            switch (choice)
            {
                case 1:
                {
                    TreatmentPlan[] allPlans = clinic.TreatmentPlans.GetAll();
                    DisplayTreatmentPlans(allPlans);
                    break;
                }
                case 2:
                {
                    Console.WriteLine("Заповніть дані плану лікування:");
                    TreatmentPlan plan = FormBuilder.Build<TreatmentPlan>();
                    if (clinic.TreatmentPlans.Add(plan))
                    {
                        Console.WriteLine($"План лікування #{plan.Id} успішно додано.");
                        clinic.Logger.LogInfo($"Додано план лікування #{plan.Id} для пацієнта #{plan.PatientId}");
                    }
                    break;
                }
                case 3:
                {
                    Console.Write("ID пацієнта: ");
                    if (!int.TryParse(Console.ReadLine(), out int patientId))
                    {
                        Console.WriteLine("Некоректний ID пацієнта.");
                        break;
                    }

                    TreatmentPlan[] patientPlans = clinic.TreatmentPlans.GetByPatient(patientId);
                    DisplayTreatmentPlans(patientPlans);
                    break;
                }
                case 4:
                {
                    Console.Write("ID плану: ");
                    if (!int.TryParse(Console.ReadLine(), out int planId))
                    {
                        Console.WriteLine("Некоректний ID плану.");
                        break;
                    }

                    TreatmentPlan? plan = clinic.TreatmentPlans.GetById(planId);
                    if (plan == null)
                    {
                        Console.WriteLine("План не знайдено.");
                    }
                    else if (plan.Activate())
                    {
                        Console.WriteLine($"План #{plan.Id} активовано (статус: {plan.Status}).");
                        clinic.Logger.LogInfo($"План лікування #{plan.Id} активовано");
                    }
                    else
                    {
                        Console.WriteLine($"Неможливо активувати план #{plan.Id} зі статусом {plan.Status}.");
                    }
                    break;
                }
                case 5:
                {
                    Console.Write("ID плану: ");
                    if (!int.TryParse(Console.ReadLine(), out int planId))
                    {
                        Console.WriteLine("Некоректний ID плану.");
                        break;
                    }

                    TreatmentPlan? plan = clinic.TreatmentPlans.GetById(planId);
                    if (plan == null)
                    {
                        Console.WriteLine("План не знайдено.");
                    }
                    else if (clinic.TreatmentPlans.Complete(planId))
                    {
                        Console.WriteLine($"План #{plan.Id} завершено (статус: {plan.Status}).");
                    }
                    else
                    {
                        Console.WriteLine($"Неможливо завершити план #{plan.Id} зі статусом {plan.Status}.");
                    }
                    break;
                }
                case 6:
                {
                    Console.Write("ID плану: ");
                    if (!int.TryParse(Console.ReadLine(), out int planId))
                    {
                        Console.WriteLine("Некоректний ID плану.");
                        break;
                    }

                    TreatmentPlan? plan = clinic.TreatmentPlans.GetById(planId);
                    if (plan == null)
                    {
                        Console.WriteLine("План не знайдено.");
                    }
                    else if (plan.Cancel())
                    {
                        Console.WriteLine($"План #{plan.Id} скасовано (статус: {plan.Status}).");
                        clinic.Logger.LogInfo($"План лікування #{plan.Id} скасовано");
                    }
                    else
                    {
                        Console.WriteLine($"Неможливо скасувати план #{plan.Id} зі статусом {plan.Status}.");
                    }
                    break;
                }
                case 7:
                {
                    ModelValidator.PrintInfo(typeof(TreatmentPlan));
                    break;
                }
            }
        }
    }

    private static void DisplayTreatmentPlans(TreatmentPlan[] plans)
    {
        if (plans.Length == 0)
        {
            Console.WriteLine("Планів лікування не знайдено.");
            return;
        }

        for (int i = 0; i < plans.Length; i++)
        {
            TreatmentPlan plan = plans[i];
            Console.WriteLine($"[{plan.Id}] Пацієнт #{plan.PatientId} | Діагноз: {plan.Diagnosis} | Тривалість: {plan.DurationDays} дн. | Статус: {plan.Status}");
        }
    }

    private static void AnalyticsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Аналітика ───────────────────");
            Console.WriteLine("  1. Лікарі за навантаженням");
            Console.WriteLine("  2. Лікарі за виручкою");
            Console.WriteLine("  3. Лікарі за іменем");
            Console.WriteLine("  4. Пацієнти за кількістю візитів");
            Console.WriteLine("  5. Пацієнти за витратами");
            Console.WriteLine("  0. Назад");
            Console.Write("Оберіть: ");

            string input = Console.ReadLine() ?? "";
            if (!int.TryParse(input, out int choice))
            {
                continue;
            }

            if (choice == 0)
            {
                break;
            }

            switch (choice)
            {
                case 1:
                {
                    List<DoctorStats> stats = CollectDoctorStats(clinic);
                    stats.Sort();
                    DisplayStatsList(stats);
                    break;
                }
                case 2:
                {
                    List<DoctorStats> stats = CollectDoctorStats(clinic);
                    stats.Sort(new DoctorStatsByRevenue());
                    DisplayStatsList(stats);
                    break;
                }
                case 3:
                {
                    List<DoctorStats> stats = CollectDoctorStats(clinic);
                    stats.Sort(new DoctorStatsByName());
                    DisplayStatsList(stats);
                    break;
                }
                case 4:
                {
                    List<PatientStats> stats = CollectPatientStats(clinic);
                    stats.Sort();
                    DisplayStatsList(stats);
                    break;
                }
                case 5:
                {
                    List<PatientStats> stats = CollectPatientStats(clinic);
                    stats.Sort(new PatientStatsBySpent());
                    DisplayStatsList(stats);
                    break;
                }
            }
        }
    }

    private static List<DoctorStats> CollectDoctorStats(Clinic clinic)
    {
        List<DoctorStats> result = new List<DoctorStats>();
        foreach (DoctorStats item in clinic.Analytics.ComputeDoctorStats())
        {
            result.Add(item);
        }
        return result;
    }

    private static List<PatientStats> CollectPatientStats(Clinic clinic)
    {
        List<PatientStats> result = new List<PatientStats>();
        foreach (PatientStats item in clinic.Analytics.ComputePatientStats())
        {
            result.Add(item);
        }
        return result;
    }

    private static void DisplayStatsList<T>(List<T> items)
    {
        if (items.Count == 0)
        {
            Console.WriteLine("Даних для відображення немає.");
            return;
        }

        for (int i = 0; i < items.Count; i++)
        {
            Console.WriteLine(items[i]);
        }
    }

    private static void WaitingRoomMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Черга ───────────────────────");
            Console.WriteLine("1. Додати пацієнта до черги  2. Прийняти першого  3. Хто перший?  4. Переглянути всю чергу  0. Назад");
            Console.Write("Оберіть: ");

            string input = Console.ReadLine() ?? "";
            if (!int.TryParse(input, out int choice))
            {
                continue;
            }

            if (choice == 0)
            {
                break;
            }

            switch (choice)
            {
                case 1:
                    Console.Write("ID пацієнта: ");
                    if (!int.TryParse(Console.ReadLine(), out int patientId))
                    {
                        Console.WriteLine("Некоректний ID.");
                        break;
                    }

                    Patient? patient = clinic.Patients.FindById(patientId);
                    if (patient == null)
                    {
                        Console.WriteLine("Пацієнта не знайдено.");
                    }
                    else
                    {
                        clinic.WaitingRoom.Enqueue(patient);
                        Console.WriteLine($"Пацієнта [{patient.Id}] {patient.FullName} додано до черги.");
                    }
                    break;

                case 2:
                    try
                    {
                        Patient dequeuedPatient = clinic.WaitingRoom.Dequeue();
                        Console.WriteLine($"Прийнято: {dequeuedPatient.FullName}. У черзі лишилось: {clinic.WaitingRoom.Count}");
                    }
                    catch (InvalidOperationException)
                    {
                        Console.WriteLine("Черга порожня.");
                    }
                    break;

                case 3:
                    try
                    {
                        Patient firstPatient = clinic.WaitingRoom.Peek();
                        Console.WriteLine($"Перший у черзі: {firstPatient.FullName}");
                    }
                    catch (InvalidOperationException)
                    {
                        Console.WriteLine("Черга порожня.");
                    }
                    break;

                case 4:
                    Patient[] queueArray = clinic.WaitingRoom.ToArray();
                    if (queueArray.Length == 0)
                    {
                        Console.WriteLine("Черга порожня.");
                    }
                    else
                    {
                        Console.WriteLine("=== Поточний стан черги ===");
                        for (int i = 0; i < queueArray.Length; i++)
                        {
                            Console.WriteLine($"{i + 1}. {queueArray[i].FullName}");
                        }
                    }
                    break;
            }
        }
    }

    private static void BillingMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Рахунки ───────────────────");
            Console.WriteLine("1. Борги пацієнта  2. Всі неоплачені записи  3. Оплатити запис  4. Загальний борг клініки  0. Назад");
            Console.Write("Оберіть: ");

            string input = Console.ReadLine() ?? "";
            if (!int.TryParse(input, out int choice))
            {
                continue;
            }

            if (choice == 0)
            {
                break;
            }

            switch (choice)
            {
                case 1:
                    Console.Write("ID пацієнта: ");
                    if (!int.TryParse(Console.ReadLine(), out int patientId))
                    {
                        break;
                    }

                    IPayable[] unpaidByPatient = clinic.Billing.GetUnpaidByPatient(patientId);

                    if (unpaidByPatient.Length > 0)
                    {
                        Console.WriteLine($"Неоплачені записи пацієнта #{patientId}:");
                    }
                    clinic.Billing.DisplayUnpaid(unpaidByPatient);

                    decimal patientDebt = clinic.Billing.GetPatientDebt(patientId);
                    Console.WriteLine($"Борг: {patientDebt.ToString("F2", CultureInfo.InvariantCulture)} грн");
                    break;

                case 2:
                    IPayable[] allUnpaid = clinic.Billing.GetAllUnpaid();
                    clinic.Billing.DisplayUnpaid(allUnpaid);
                    break;

                case 3:
                    Console.Write("ID запису для оплати: ");
                    if (!int.TryParse(Console.ReadLine(), out int apptId))
                    {
                        Console.WriteLine("Не вдалося оплатити: запис не знайдено, вже оплачено або скасовано.");
                        break;
                    }

                    bool paid = clinic.Billing.PayAppointment(apptId);
                    if (paid)
                    {
                        Console.WriteLine($"Запис [{apptId}] оплачено.");
                    }
                    else
                    {
                        Console.WriteLine("Не вдалося оплатити: запис не знайдено, вже оплачено або скасовано.");
                    }
                    break;

                case 4:
                    decimal totalDebt = clinic.Billing.GetTotalDebt();
                    Console.WriteLine($"Загальний борг по клініці: {totalDebt.ToString("F2", CultureInfo.InvariantCulture)} грн");
                    break;
            }
        }
    }

    private static void AppointmentsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Записи ───────────────────");
            Console.WriteLine("1. Створити запис  ...  8. Скасувати всі записи пацієнта  9. За типом прийому  0. Назад");
            Console.Write("Оберіть: ");

            string input = Console.ReadLine() ?? "";
            if (!int.TryParse(input, out int choice)) continue;
            if (choice == 0) break;

            switch (choice)
            {
                case 8:
                    Console.Write("ID пацієнта: ");
                    if (!int.TryParse(Console.ReadLine(), out int patientId))
                    {
                        break;
                    }

                    Console.Write("Причина (Enter — без причини): ");
                    string reason = Console.ReadLine() ?? "";

                    Appointment[] patientAppointments = clinic.Appointments.GetByPatient(patientId);
                    int cancelledCount = clinic.Appointments.CancelAll(patientAppointments, reason);
                    Console.WriteLine($"Скасовано записів: {cancelledCount}");
                    if (cancelledCount > 0)
                    {
                        clinic.Logger.LogInfo($"Скасовано записів пацієнта #{patientId}: {cancelledCount}");
                    }
                    break;

                case 9:
                    Console.WriteLine("1. Термінові");
                    Console.WriteLine("2. Консультації спеціаліста");
                    Console.WriteLine("3. Звичайні");
                    Console.Write("Оберіть: ");
                    string typeChoice = Console.ReadLine() ?? "";

                    switch (typeChoice)
                    {
                        case "1":
                            clinic.Appointments.DisplayList(clinic.Appointments.GetUrgent());
                            break;
                        case "2":
                            clinic.Appointments.DisplayList(clinic.Appointments.GetSpecialist());
                            break;
                        case "3":
                            clinic.Appointments.DisplayList(clinic.Appointments.GetRegular());
                            break;
                        default:
                            Console.WriteLine("Невірний вибір типу прийому.");
                            break;
                    }
                    break;
            }
        }
    }

    private static void DoctorsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine("\n── Лікарі ───────────────────");
            Console.WriteLine("1. Перегляд  ...  5. Вільні години лікаря  0. Назад");
            Console.Write("Оберіть: ");

            string input = Console.ReadLine() ?? "";
            if (!int.TryParse(input, out int choice)) continue;
            if (choice == 0) break;

            switch (choice)
            {
                case 5:
                    Console.Write("ID лікаря: ");
                    if (!int.TryParse(Console.ReadLine(), out int doctorId))
                    {
                        Console.WriteLine("Лікаря не знайдено");
                        break;
                    }

                    Doctor? doctor = clinic.Doctors.FindById(doctorId);
                    if (doctor == null)
                    {
                        Console.WriteLine("Лікаря не знайдено");
                        break;
                    }

                    ISchedulable schedulable = doctor;

                    Console.Write("Дата (dd.MM.yyyy): ");
                    string dateStr = Console.ReadLine() ?? "";
                    if (!DateTime.TryParseExact(dateStr, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date))
                    {
                        Console.WriteLine("Некоректний формат дати.");
                        break;
                    }

                    Console.Write("Скільки слотів: ");
                    if (!int.TryParse(Console.ReadLine(), out int slotCount))
                    {
                        Console.WriteLine("Некоректна кількість слотів.");
                        break;
                    }

                    try
                    {
                        DateTime[] slots = schedulable.GetAvailableSlots(date, slotCount);
                        for (int i = 0; i < slots.Length; i++)
                        {
                            Console.WriteLine(slots[i].ToString("HH:mm"));
                        }
                    }
                    catch (ArgumentOutOfRangeException ex)
                    {
                        Console.WriteLine($"Помилка: {ex.Message}");
                        clinic.Logger.LogWarning($"Помилка введення: {ex.Message}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Помилка: {ex.Message}");
                        clinic.Logger.LogWarning($"Помилка введення: {ex.Message}");
                    }
                    break;
            }
        }
    }

    private static void PatientsMenu(Clinic clinic) { }
    private static void MedicalRecordsMenu(Clinic clinic) { }
}