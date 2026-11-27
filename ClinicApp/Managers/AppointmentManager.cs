using System;
using System.Globalization;
using ClinicApp.Events;
using ClinicApp.Interfaces;
using ClinicApp.Models;

namespace ClinicApp.Managers;

public class AppointmentManager
{
    private const int MaxAppointments = 500;
    private Appointment[] _appointments = new Appointment[MaxAppointments];
    private int _count = 0;

    private PatientManager _patients;
    private DoctorManager _doctors;

    public event EventHandler<AppointmentEventArgs>? AppointmentBooked;
    public event EventHandler<AppointmentEventArgs>? AppointmentCancelled;
    public event EventHandler<AppointmentEventArgs>? AppointmentCompleted;
    public event EventHandler<AppointmentEventArgs>? UrgentAppointmentBooked;

    public int Count => _count;

    public Appointment[] GetAll()
    {
        Appointment[] result = new Appointment[Count];

        for (int i = 0; i < Count; i++)
        {
            result[i] = _appointments[i];
        }

        return result;
    }

    public int CancelAll(
        ICancellable[] items,
        string reason = "")
    {
        int cancelledCount = 0;

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] != null && items[i].Cancel(reason))
            {
                cancelledCount++;

                if (items[i] is Appointment appt)
                {
                    AppointmentCancelled?.Invoke(
                        this,
                        new AppointmentEventArgs(
                            appt.Id,
                            appt.PatientId,
                            appt.DoctorId,
                            appt.ScheduledAt,
                            appt.Notes ?? ""));
                }
            }
        }

        return cancelledCount;
    }

    public Appointment? this[int index]
    {
        get
        {
            if (index < 0 || index >= _count)
            {
                return null;
            }
            return _appointments[index];
        }
    }

    public AppointmentManager(PatientManager patients, DoctorManager doctors)
    {
        _patients = patients;
        _doctors = doctors;
    }

    private Appointment? FindById(int id)
    {
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].Id == id)
            {
                return _appointments[i];
            }
        }
        return null;
    }

    private bool CanBook(int patientId, int doctorId)
    {
        if (_count >= MaxAppointments)
        {
            Console.WriteLine("Error: reached limit of appointments.");
            return false;
        }

        Patient? patient = _patients.FindById(patientId);
        if (patient == null)
        {
            Console.WriteLine($"Error: patient with ID [{patientId}] not found.");
            return false;
        }

        Doctor? doctor = _doctors.FindById(doctorId);
        if (doctor == null)
        {
            Console.WriteLine($"Error: Doctor with ID [{doctorId}] not found.");
            return false;
        }

        return true;
    }

    private bool FinalizeBook(Appointment appt)
    {
        _appointments[_count] = appt;
        _count++;

        Patient? patient = _patients.FindById(appt.PatientId);
        Doctor? doctor = _doctors.FindById(appt.DoctorId);

        string patientName = patient != null ? patient.FullName : $"#{appt.PatientId}";
        string doctorName = doctor != null ? doctor.FullName : $"#{appt.DoctorId}";

        Console.WriteLine($"Appointment [{appt.Id}] created: {patientName} → {doctorName} at {appt.ScheduledAt:dd.MM.yyyy HH:mm}");

        AppointmentBooked?.Invoke(
            this,
            new AppointmentEventArgs(
                appt.Id,
                appt.PatientId,
                appt.DoctorId,
                appt.ScheduledAt,
                appt.Notes ?? ""));

        return true;
    }

    public bool Book(int patientId, int doctorId, DateTime scheduledAt, int durationMinutes = 30)
    {
        if (!CanBook(patientId, doctorId))
        {
            return false;
        }

        return FinalizeBook(new RegularAppointment(patientId, doctorId, scheduledAt, durationMinutes));
    }

    public bool BookUrgent(int patientId, int doctorId, DateTime scheduledAt, string urgencyNote = "", int durationMinutes = 30)
    {
        if (!CanBook(patientId, doctorId))
        {
            return false;
        }

        UrgentAppointment appt = new UrgentAppointment(patientId, doctorId, scheduledAt, urgencyNote, durationMinutes);
        if (!FinalizeBook(appt))
        {
            return false;
        }

        string note = !string.IsNullOrEmpty(appt.Notes) ? appt.Notes : urgencyNote;

        UrgentAppointmentBooked?.Invoke(
            this,
            new AppointmentEventArgs(
                appt.Id,
                appt.PatientId,
                appt.DoctorId,
                appt.ScheduledAt,
                note));

        return true;
    }

    public bool BookSpecialist(int patientId, int doctorId, DateTime scheduledAt, string topic = "", int durationMinutes = 45)
    {
        if (!CanBook(patientId, doctorId))
        {
            return false;
        }

        return FinalizeBook(new SpecialistAppointment(patientId, doctorId, scheduledAt, topic, durationMinutes));
    }

    public bool Cancel(int id, string reason = "")
    {
        Appointment? appt = FindById(id);
        if (appt == null)
        {
            Console.WriteLine($"Appointment with ID [{id}] not found.");
            return false;
        }

        bool success = appt.Cancel(reason);
        if (success)
        {
            Console.WriteLine($"Appointment [{id}] cancelled.");
            AppointmentCancelled?.Invoke(
                this,
                new AppointmentEventArgs(
                    appt.Id,
                    appt.PatientId,
                    appt.DoctorId,
                    appt.ScheduledAt,
                    appt.Notes ?? ""));
        }
        else
        {
            Console.WriteLine($"Impossible to cancel [{id}] with status '{appt.Status}'.");
        }
        return success;
    }

    public bool Complete(int id)
    {
        Appointment? appt = FindById(id);
        if (appt == null)
        {
            Console.WriteLine($"Appointment with ID [{id}] not found.");
            return false;
        }

        bool success = appt.Complete();
        if (success)
        {
            Console.WriteLine($"Appointment [{id}] successfully finished.");
            AppointmentCompleted?.Invoke(
                this,
                new AppointmentEventArgs(
                    appt.Id,
                    appt.PatientId,
                    appt.DoctorId,
                    appt.ScheduledAt,
                    appt.Notes ?? ""));
        }
        else
        {
            Console.WriteLine($"Impossible to finish appointment [{id}] with status '{appt.Status}'.");
        }
        return success;
    }

    public Appointment[] GetByPatient(int patientId)
    {
        int matchCount = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].PatientId == patientId)
            {
                matchCount++;
            }
        }

        Appointment[] result = new Appointment[matchCount];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].PatientId == patientId)
            {
                result[index] = _appointments[i];
                index++;
            }
        }
        return result;
    }

    public Appointment[] GetByDoctor(int doctorId)
    {
        int matchCount = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].DoctorId == doctorId)
            {
                matchCount++;
            }
        }

        Appointment[] result = new Appointment[matchCount];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].DoctorId == doctorId)
            {
                result[index] = _appointments[i];
                index++;
            }
        }
        return result;
    }

    public Appointment[] GetByDate(DateTime date)
    {
        int matchCount = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].ScheduledAt.Date == date.Date)
            {
                matchCount++;
            }
        }

        Appointment[] result = new Appointment[matchCount];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].ScheduledAt.Date == date.Date)
            {
                result[index] = _appointments[i];
                index++;
            }
        }
        return result;
    }

    public Appointment[] GetByDate(int year, int month, int day)
    {
        return GetByDate(new DateTime(year, month, day));
    }

    public Appointment[] GetUpcoming()
    {
        int matchCount = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].IsUpcoming)
            {
                matchCount++;
            }
        }

        Appointment[] result = new Appointment[matchCount];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i].IsUpcoming)
            {
                result[index] = _appointments[i];
                index++;
            }
        }
        return result;
    }

    public Appointment[] GetUrgent()
    {
        int matchCount = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is UrgentAppointment)
            {
                matchCount++;
            }
        }

        Appointment[] result = new Appointment[matchCount];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is UrgentAppointment)
            {
                result[index] = _appointments[i];
                index++;
            }
        }
        return result;
    }

    public Appointment[] GetSpecialist()
    {
        int matchCount = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is SpecialistAppointment)
            {
                matchCount++;
            }
        }

        Appointment[] result = new Appointment[matchCount];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is SpecialistAppointment)
            {
                result[index] = _appointments[i];
                index++;
            }
        }
        return result;
    }

    public Appointment[] GetRegular()
    {
        int matchCount = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is RegularAppointment)
            {
                matchCount++;
            }
        }

        Appointment[] result = new Appointment[matchCount];
        int index = 0;
        for (int i = 0; i < _count; i++)
        {
            if (_appointments[i] is RegularAppointment)
            {
                result[index] = _appointments[i];
                index++;
            }
        }
        return result;
    }

    public void DisplayAppointment(Appointment appt)
    {
        Patient? p = _patients.FindById(appt.PatientId);
        Doctor? d = _doctors.FindById(appt.DoctorId);

        string pName = (p != null) ? p.FullName : $"Patient #{appt.PatientId}";
        string dName = (d != null) ? d.FullName : $"Doctor #{appt.DoctorId}";

        string formattedCost = appt.GetCost().ToString("F2", CultureInfo.InvariantCulture);
        string baseInfo = $"[{appt.Id}] {appt.GetDescription()} | {pName} → {dName} | {appt.ScheduledAt:dd.MM.yyyy HH:mm}–{appt.EndsAt:HH:mm} | {appt.Status}";

        if (!string.IsNullOrEmpty(appt.Notes))
        {
            Console.WriteLine($"{baseInfo} | {appt.Notes} | {formattedCost} грн");
        }
        else
        {
            Console.WriteLine($"{baseInfo} | {formattedCost} грн");
        }
    }

    public void DisplayList(Appointment[] list)
    {
        if (list.Length == 0)
        {
            Console.WriteLine("No appointments found.");
            return;
        }

        for (int i = 0; i < list.Length; i++)
        {
            DisplayAppointment(list[i]);
        }
    }
}