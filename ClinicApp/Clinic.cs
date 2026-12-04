using System;
using ClinicApp.Models;
using ClinicApp.Managers;
using ClinicApp.Utils;

namespace ClinicApp;

public class Clinic
{
    public string Name { get; }
    public PatientManager Patients { get; }
    public DoctorManager Doctors { get; }
    public AppointmentManager Appointments { get; }
    public MedicalRecordManager MedicalRecords { get; }
    public BillingManager Billing { get; }
    public AnalyticsManager Analytics { get; }
    public ReportManager Reports { get; }
    public TreatmentPlanManager TreatmentPlans { get; }
    public WaitingQueue<Patient> WaitingRoom { get; }
    public ClinicLogger Logger { get; }
    public ClinicExporter Exporter { get; }
    public SessionManager Session { get; }
    public PatientPassportWriter Passport { get; }
    public SessionEventTracker Tracker { get; }
    public AppointmentPipeline Pipeline { get; }

    public Clinic(string name)
    {
        Name = name;
        Patients = new PatientManager();
        Doctors = new DoctorManager();
        MedicalRecords = new MedicalRecordManager();
        Appointments = new AppointmentManager(Patients, Doctors);
        Billing = new BillingManager(Appointments);
        Analytics = new AnalyticsManager(Appointments, Doctors, Patients);
        Reports = new ReportManager(Appointments, Doctors, Patients);
        TreatmentPlans = new TreatmentPlanManager();
        WaitingRoom = new WaitingQueue<Patient>();
        Logger = new ClinicLogger();
        Exporter = new ClinicExporter(this);
        Session = new SessionManager();
        Passport = new PatientPassportWriter(this);
        Tracker = new SessionEventTracker(this);
        Pipeline = new AppointmentPipeline();

        SubscribeEvents();
    }

    private void SubscribeEvents()
    {
        Appointments.AppointmentBooked += Logger.OnAppointmentBooked;
        Appointments.AppointmentCancelled += Logger.OnAppointmentCancelled;
        Appointments.AppointmentCompleted += Logger.OnAppointmentCompleted;
        Appointments.UrgentAppointmentBooked += Logger.OnUrgentAppointmentBooked;
        Patients.PatientAdded += Logger.OnPatientAdded;
        Billing.PaymentReceived += Logger.OnPaymentReceived;
        TreatmentPlans.PlanCompleted += Logger.OnPlanCompleted;

        Patients.PatientAdded += Passport.OnPatientAdded;
        Appointments.AppointmentCompleted += Passport.OnAppointmentCompleted;
        TreatmentPlans.PlanCompleted += Passport.OnPlanCompleted;

        Appointments.AppointmentBooked += Tracker.OnAppointmentBooked;
        Appointments.AppointmentCancelled += Tracker.OnAppointmentCancelled;
        Appointments.AppointmentCompleted += Tracker.OnAppointmentCompleted;
        Appointments.UrgentAppointmentBooked += Tracker.OnUrgentAppointmentBooked;
        Patients.PatientAdded += Tracker.OnPatientAdded;
        Billing.PaymentReceived += Tracker.OnPaymentReceived;
        TreatmentPlans.PlanCompleted += Tracker.OnPlanCompleted;
    }

    public void DisplaySchedule(DateTime date)
    {
        Console.WriteLine($"\n=== Schedule on {date:dd.MM.yyyy} ===");
        Appointment[] dailyAppointments = Appointments.GetByDate(date);
        Appointments.DisplayList(dailyAppointments);
    }

    public void GenerateReport()
    {
        Console.WriteLine("\n╔══════════════════════════════════════════════╗");
        Console.WriteLine($"║  Report — {Name}");
        Console.WriteLine("╠══════════════════════════════════════════════╣");
        Console.WriteLine($"║  Patient:          {Patients.Count}");
        Console.WriteLine($"║  Doctors:          {Doctors.Count}");

        Appointment[] upcoming = Appointments.GetUpcoming();
        Console.WriteLine($"║  Future appointments:  {upcoming.Length}");
        Console.WriteLine("╠══════════════════════════════════════════════╣");
        Console.WriteLine("║  Workload of doctors (upcoming appointments):");

        Doctor[] allDoctors = Doctors.GetAll();
        for (int i = 0; i < allDoctors.Length; i++)
        {
            int count = 0;
            for (int j = 0; j < upcoming.Length; j++)
            {
                if (upcoming[j].DoctorId == allDoctors[i].Id)
                {
                    count++;
                }
            }
            Console.WriteLine($"║    {allDoctors[i].FullName} ({allDoctors[i].Speciality}): {count} appointments");
        }
        Console.WriteLine("╚══════════════════════════════════════════════╝\n");
    }
}