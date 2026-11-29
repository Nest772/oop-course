using System;
using System.Collections.Generic;
using System.Linq;
using ClinicApp.Models;

namespace ClinicApp.Managers;

public class AnalyticsManager
{
    private readonly AppointmentManager _appointments;
    private readonly DoctorManager _doctors;
    private readonly PatientManager _patients;

    public AnalyticsManager(
        AppointmentManager appointments,
        DoctorManager doctors,
        PatientManager patients)
    {
        _appointments = appointments ?? throw new ArgumentNullException(nameof(appointments));
        _doctors = doctors ?? throw new ArgumentNullException(nameof(doctors));
        _patients = patients ?? throw new ArgumentNullException(nameof(patients));
    }

    public IEnumerable<DoctorStats> ComputeDoctorStats()
    {
        Doctor[] doctors = _doctors.GetAll();
        Appointment[] appointments = _appointments.GetAll();

        return doctors.Select(doctor =>
        {
            var doctorAppointments = appointments.Where(a => a.DoctorId == doctor.Id);

            int count = doctorAppointments.Count();
            decimal totalRevenue = doctorAppointments.Sum(a => a.GetCost());
            DateTime lastDate = doctorAppointments.Any()
                ? doctorAppointments.Max(a => a.ScheduledAt)
                : DateTime.MinValue;

            return new DoctorStats(
                doctor.Id,
                doctor.FullName,
                count,
                totalRevenue,
                lastDate);
        });
    }

    public IEnumerable<PatientStats> ComputePatientStats()
    {
        Patient[] patients = _patients.GetAll();
        Appointment[] appointments = _appointments.GetAll();

        return patients.Select(patient =>
        {
            var patientAppointments = appointments.Where(a => a.PatientId == patient.Id);

            int count = patientAppointments.Count();
            decimal totalSpent = patientAppointments.Sum(a => a.GetCost());
            DateTime lastDate = patientAppointments.Any()
                ? patientAppointments.Max(a => a.ScheduledAt)
                : DateTime.MinValue;

            return new PatientStats(
                patient.Id,
                patient.FullName,
                count,
                totalSpent,
                lastDate);
        });
    }
}