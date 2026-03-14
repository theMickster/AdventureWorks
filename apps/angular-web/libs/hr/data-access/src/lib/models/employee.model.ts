/**
 * HumanResources.Employee entity with personal and employment details.
 * The API returns null for marital status, gender, national ID, birth date and leave hours
 * unless the caller has the HR or Admin role.
 */
export interface Employee {
  readonly id: number;
  readonly firstName: string;
  readonly lastName: string;
  readonly middleName: string | null;
  readonly title: string | null;
  readonly suffix: string | null;
  readonly jobTitle: string;
  readonly maritalStatus: 'M' | 'S' | null;
  readonly gender: 'M' | 'F' | null;
  readonly salariedFlag: boolean;
  readonly organizationLevel: number | null;
  readonly nationalIdNumber: string | null;
  readonly loginId: string;
  readonly birthDate: string | null;
  readonly hireDate: string;
  readonly currentFlag: boolean;
  readonly vacationHours: number | null;
  readonly sickLeaveHours: number | null;
  readonly emailAddress: string | null;
  readonly currentDepartment: string | null;
  readonly modifiedDate: string;
}
