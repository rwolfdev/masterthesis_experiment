using DutyRoster.Domain.Absences;
using DutyRoster.Domain.Common;
using DutyRoster.Domain.Employees;
using DutyRoster.Domain.Qualifications;
using DutyRoster.Domain.Scheduling;
using DutyRoster.Domain.ShiftTypes;

namespace DutyRoster.Web.Display;

/// <summary>
/// Maps the language-neutral error codes of the domain and application layers to German display texts.
/// </summary>
public static class ErrorTexts
{
    private const string Fallback = "Die Eingabe konnte nicht gespeichert werden.";

    private static readonly Dictionary<string, string> Texts = new(StringComparer.Ordinal)
    {
        [QualificationErrors.NameRequired.Code] = "Bitte geben Sie einen Namen ein.",
        [QualificationErrors.NameNotUnique.Code] = "Eine Qualifikation mit diesem Namen ist bereits vorhanden.",
        [QualificationErrors.NotFound.Code] = "Die Qualifikation wurde nicht gefunden.",
        [EmployeeErrors.NameRequired.Code] = "Bitte geben Sie einen Namen ein.",
        [EmployeeErrors.NotFound.Code] = "Die Person wurde nicht gefunden.",
        [EmployeeErrors.QualificationNotFound.Code] = "Mindestens eine ausgewählte Qualifikation ist nicht vorhanden.",
        [ShiftTypeErrors.NameRequired.Code] = "Bitte geben Sie einen Namen ein.",
        [ShiftTypeErrors.NameNotUnique.Code] = "Ein Schichttyp mit diesem Namen ist bereits vorhanden.",
        [ShiftTypeErrors.StartRequired.Code] = "Bitte geben Sie einen Beginn ein.",
        [ShiftTypeErrors.EndRequired.Code] = "Bitte geben Sie ein Ende ein.",
        [ShiftTypeErrors.StartEqualsEnd.Code] = "Beginn und Ende dürfen nicht gleich sein.",
        [ShiftTypeErrors.RequiredStaffInvalid.Code] = "Bitte geben Sie als Personalbedarf eine ganze Zahl ab 1 ein.",
        [ShiftTypeErrors.RequirementMinimumCountInvalid.Code] = "Bitte geben Sie als Mindestanzahl je gewählter Qualifikation eine ganze Zahl ab 1 ein.",
        [ShiftTypeErrors.RequirementExceedsRequiredStaff.Code] = "Die Mindestanzahl einer Qualifikation darf den Personalbedarf nicht übersteigen.",
        [ShiftTypeErrors.RequirementDuplicate.Code] = "Jede Qualifikation darf nur einmal gefordert werden.",
        [ShiftTypeErrors.RequirementQualificationNotFound.Code] = "Mindestens eine der gewählten Qualifikationen ist nicht vorhanden.",
        [ShiftTypeErrors.OnCallNotEditable.Code] = "Der Rufdienst ist systemseitig vorgegeben und kann nicht bearbeitet werden.",
        [ShiftTypeErrors.NotFound.Code] = "Der Schichttyp wurde nicht gefunden.",
        [AssignmentErrors.NotFound.Code] = "Die Zuweisung wurde nicht gefunden.",
        [AssignmentErrors.WorkShiftRequired.Code] = "Bitte wählen Sie eine Arbeitsschicht aus.",
        [IsoWeekErrors.Invalid.Code] = "Diese Kalenderwoche gibt es nicht.",
        [AbsenceErrors.FromRequired.Code] = "Bitte geben Sie den ersten Tag der Abwesenheit ein.",
        [AbsenceErrors.ToRequired.Code] = "Bitte geben Sie den letzten Tag der Abwesenheit ein.",
        [AbsenceErrors.ToBeforeFrom.Code] = "Der letzte Tag darf nicht vor dem ersten Tag liegen.",
        [AbsenceErrors.KindRequired.Code] = "Bitte wählen Sie die Art der Abwesenheit aus.",
        [AbsenceErrors.NotFound.Code] = "Die Abwesenheit wurde nicht gefunden.",
        [WeekPlanErrors.HasViolations.Code] =
            "Der Plan kann nicht freigegeben werden, weil er Regelverstöße oder Rufdienstlücken enthält.",
        [WeekPlanErrors.HasQualificationShortfalls.Code] =
            "Der Plan kann nicht freigegeben werden, weil Qualifikationen fehlen. Erlauben Sie dafür die Unterbesetzung einer Qualifikation für diese Woche.",
    };

    /// <summary>
    /// Gets the German display text of an error.
    /// </summary>
    /// <param name="error">The error.</param>
    /// <returns>The German text, or a generic German text for an unmapped error code.</returns>
    public static string For(DomainError error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return Texts.GetValueOrDefault(error.Code, Fallback);
    }
}
