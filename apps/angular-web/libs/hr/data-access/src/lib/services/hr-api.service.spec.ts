import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ENVIRONMENT, SKIP_FORBIDDEN_TOAST } from '@adventureworks-web/shared/util';
import { HrApiService } from './hr-api.service';
import type { Employee } from '../models/employee.model';
import type { EmployeeOrgTreeItem } from '../models/employee-org-tree-item.model';
import type { EmployeeCreate } from '../models/employee-create.model';
import type { EmployeeUpdate } from '../models/employee-update.model';
import type { EmployeeSearchBody } from '../models/employee-search.model';
import type {
  EmployeeHire,
  EmployeeTerminate,
  EmployeeRehire,
  EmployeeLifecycleStatus,
} from '../models/employee-lifecycle.model';
import type { JsonPatchOperation } from '../models/json-patch.model';
import type { DepartmentCreate } from '../models/department-create.model';
import type { DepartmentUpdate } from '../models/department-update.model';
import type { DepartmentHeadcount } from '../models/department-headcount.model';
import type { EmployeeAggregates } from '../models/employee-aggregates.model';
import type { EmployeeDepartmentHistory } from '../models/employee-department-history.model';
import type { EmployeePayHistory } from '../models/employee-pay-history.model';
import type { Department, SearchResult } from '@adventureworks-web/shared/data-access';

const mockEnvironment = {
  production: false,
  defaultLocale: 'en',
  api: {
    primary: { baseUrl: 'https://localhost:44369/api', name: 'Test API' },
  },
};

const BASE_URL = 'https://localhost:44369/api';

const mockEmployee: Employee = {
  id: 1,
  firstName: 'Ken',
  lastName: 'Sánchez',
  middleName: 'J',
  title: 'Mr.',
  suffix: null,
  jobTitle: 'Chief Executive Officer',
  maritalStatus: 'S',
  gender: 'M',
  salariedFlag: true,
  organizationLevel: 0,
  nationalIdNumber: '295847284',
  loginId: 'adventure-works\\ken0',
  birthDate: '1969-01-29',
  hireDate: '2009-01-14',
  currentFlag: true,
  vacationHours: 99,
  sickLeaveHours: 69,
  emailAddress: 'ken0@adventure-works.com',
  currentDepartment: 'Executive',
  modifiedDate: '2024-01-01T00:00:00',
};

describe('HrApiService', () => {
  let service: HrApiService;
  let httpTesting: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: ENVIRONMENT, useValue: mockEnvironment }],
    });
    service = TestBed.inject(HrApiService);
    httpTesting = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTesting.verify();
  });

  it('should be injectable', () => {
    expect(service).toBeTruthy();
  });

  describe('CRUD', () => {
    it('should GET a single employee by id', () => {
      service.getEmployee(1).subscribe((result) => {
        expect(result).toEqual(mockEmployee);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/1`);
      expect(req.request.method).toBe('GET');
      req.flush(mockEmployee);
    });

    it('should GET employees without params', () => {
      const mockData: SearchResult<Employee> = {
        pageNumber: 1,
        pageSize: 10,
        totalPages: 1,
        hasPreviousPage: false,
        hasNextPage: false,
        totalRecords: 1,
        results: [mockEmployee],
      };

      service.getEmployees().subscribe((result) => {
        expect(result).toEqual(mockData);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees`);
      expect(req.request.method).toBe('GET');
      req.flush(mockData);
    });

    it('should GET employees with params', () => {
      const mockData: SearchResult<Employee> = {
        pageNumber: 2,
        pageSize: 20,
        totalPages: 3,
        hasPreviousPage: true,
        hasNextPage: true,
        totalRecords: 50,
        results: [],
      };

      service.getEmployees({ pageNumber: 2, pageSize: 20, orderBy: 'lastName' }).subscribe((result) => {
        expect(result).toEqual(mockData);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees?pageNumber=2&pageSize=20&orderBy=lastName`);
      expect(req.request.method).toBe('GET');
      req.flush(mockData);
    });

    it('should POST to search employees with query params', () => {
      const body: EmployeeSearchBody = { lastName: 'Sánchez' };
      const mockData: SearchResult<Employee> = {
        pageNumber: 1,
        pageSize: 10,
        totalPages: 1,
        hasPreviousPage: false,
        hasNextPage: false,
        totalRecords: 1,
        results: [mockEmployee],
      };

      service.searchEmployees({ pageNumber: 1, pageSize: 10 }, body).subscribe((result) => {
        expect(result).toEqual(mockData);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/search?pageNumber=1&pageSize=10`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(body);
      req.flush(mockData);
    });

    it('should POST to create an employee', () => {
      const body: EmployeeCreate = {
        firstName: 'Jane',
        lastName: 'Doe',
        jobTitle: 'Design Engineer',
        maritalStatus: 'S',
        gender: 'F',
        salariedFlag: true,
        nationalIdNumber: '123456789',
        loginId: 'adventure-works\\jane0',
        birthDate: '1990-01-15',
        phone: { phoneNumber: '555-0100', phoneNumberTypeId: 1 },
        emailAddress: 'jane0@adventure-works.com',
        address: {
          addressLine1: '123 Main St',
          city: 'Seattle',
          stateProvince: { id: 79, name: 'Washington', code: 'WA' },
          postalCode: '98101',
        },
        addressTypeId: 2,
      };

      service.createEmployee(body).subscribe((result) => {
        expect(result.id).toBe(300);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(body);
      req.flush({ ...mockEmployee, id: 300, firstName: 'Jane', lastName: 'Doe' });
    });

    it('should PUT to update an employee', () => {
      const body: EmployeeUpdate = {
        id: 1,
        firstName: 'Ken',
        lastName: 'Sánchez',
        jobTitle: 'Chief Executive Officer',
        maritalStatus: 'M',
        gender: 'M',
      };

      service.updateEmployee(1, body).subscribe((result) => {
        expect(result).toEqual(mockEmployee);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/1`);
      expect(req.request.method).toBe('PUT');
      expect(req.request.body).toEqual(body);
      req.flush(mockEmployee);
    });

    it('should PATCH an employee with JSON Patch operations', () => {
      const operations: JsonPatchOperation[] = [{ op: 'replace', path: '/jobTitle', value: 'Senior Engineer' }];

      service.patchEmployee(1, operations).subscribe((result) => {
        expect(result).toEqual(mockEmployee);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/1`);
      expect(req.request.method).toBe('PATCH');
      expect(req.request.body).toEqual(operations);
      req.flush(mockEmployee);
    });
  });

  describe('Org Tree', () => {
    // CEO + VP Sales — verified against the local AdventureWorks DB
    const mockOrgTree: EmployeeOrgTreeItem[] = [
      {
        employeeId: 1,
        fullName: 'Ken Sánchez',
        jobTitle: 'Chief Executive Officer',
        departmentName: 'Executive',
        organizationLevel: null,
        parentEmployeeId: null,
      },
      {
        employeeId: 273,
        fullName: 'Brian Welcker',
        jobTitle: 'Vice President of Sales',
        departmentName: 'Sales',
        organizationLevel: 1,
        parentEmployeeId: null,
      },
    ];

    it('should GET the org tree', () => {
      service.getOrgTree().subscribe((result) => {
        expect(result).toEqual(mockOrgTree);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/org-tree`);
      expect(req.request.method).toBe('GET');
      req.flush(mockOrgTree);
    });
  });

  describe('Lifecycle', () => {
    it('should POST to hire an employee', () => {
      const body: EmployeeHire = {
        employeeId: 1,
        hireDate: '2024-06-01',
        departmentId: 1,
        shiftId: 1,
        initialPayRate: 25.0,
        payFrequency: 2,
      };
      const mockResponse = { businessEntityId: 1, message: 'Employee hired successfully' };

      service.hireEmployee(1, body).subscribe((result) => {
        expect(result).toEqual(mockResponse);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/1/lifecycle/hire`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(body);
      req.flush(mockResponse);
    });

    it('should POST to terminate an employee', () => {
      const body: EmployeeTerminate = {
        employeeId: 1,
        terminationDate: '2024-12-31',
        reason: 'Resignation',
        terminationType: 'Voluntary',
        eligibleForRehire: true,
      };
      const mockResponse = { message: 'Employee terminated successfully' };

      service.terminateEmployee(1, body).subscribe((result) => {
        expect(result).toEqual(mockResponse);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/1/lifecycle/terminate`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(body);
      req.flush(mockResponse);
    });

    it('should POST to rehire an employee', () => {
      const body: EmployeeRehire = {
        employeeId: 1,
        rehireDate: '2025-03-01',
        departmentId: 2,
        shiftId: 1,
        payRate: 30.0,
        payFrequency: 2,
        restoreSeniority: true,
      };
      const mockResponse = { businessEntityId: 1, message: 'Employee rehired successfully' };

      service.rehireEmployee(1, body).subscribe((result) => {
        expect(result).toEqual(mockResponse);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/1/lifecycle/rehire`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(body);
      req.flush(mockResponse);
    });

    it('should GET lifecycle status for an employee', () => {
      const mockStatus: EmployeeLifecycleStatus = {
        employeeId: 1,
        fullName: 'Ken J Sánchez',
        employmentStatus: 'Active',
        hireDate: '2009-01-14',
        terminationDate: null,
        daysEmployed: 5543,
        currentDepartment: 'Executive',
        currentShift: 'Day',
        departmentStartDate: '2009-01-14',
        currentPayRate: 125.5,
        payRateEffectiveDate: '2009-01-14',
        vacationHoursBalance: 99,
        sickLeaveHoursBalance: 69,
        eligibleForRehire: true,
        rehireCount: null,
      };

      service.getLifecycleStatus(1).subscribe((result) => {
        expect(result).toEqual(mockStatus);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/1/lifecycle/status`);
      expect(req.request.method).toBe('GET');
      req.flush(mockStatus);
    });
  });

  describe('Departments', () => {
    // Department 1 — Engineering / Research and Development (verified against the local AdventureWorks DB)
    const mockDepartment: Department = {
      id: 1,
      name: 'Engineering',
      groupName: 'Research and Development',
      modifiedDate: '2008-04-30T00:00:00',
    };

    it('should GET all departments', () => {
      service.getDepartments().subscribe((result) => {
        expect(result).toEqual([mockDepartment]);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/departments`);
      expect(req.request.method).toBe('GET');
      req.flush([mockDepartment]);
    });

    it('should GET a single department by id', () => {
      service.getDepartment(1).subscribe((result) => {
        expect(result).toEqual(mockDepartment);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/departments/1`);
      expect(req.request.method).toBe('GET');
      req.flush(mockDepartment);
    });

    it('should POST to create a department', () => {
      const body: DepartmentCreate = { name: 'Robotics', groupName: 'Research and Development' };

      service.createDepartment(body).subscribe((result) => {
        expect(result.id).toBe(17);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/departments`);
      expect(req.request.method).toBe('POST');
      expect(req.request.body).toEqual(body);
      req.flush({ ...mockDepartment, id: 17, name: 'Robotics' });
    });

    it('should PUT to update a department', () => {
      const body: DepartmentUpdate = { id: 1, name: 'Engineering', groupName: 'Research and Development' };

      service.updateDepartment(1, body).subscribe((result) => {
        expect(result).toEqual(mockDepartment);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/departments/1`);
      expect(req.request.method).toBe('PUT');
      expect(req.request.body).toEqual(body);
      req.flush(mockDepartment);
    });

    it('should GET department headcount', () => {
      const mockHeadcount: DepartmentHeadcount = {
        departmentId: 1,
        departmentName: 'Engineering',
        activeEmployeeCount: 6,
      };

      service.getDepartmentHeadcount(1).subscribe((result) => {
        expect(result).toEqual(mockHeadcount);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/departments/1/headcount`);
      expect(req.request.method).toBe('GET');
      req.flush(mockHeadcount);
    });

    it('should GET department employees without params', () => {
      service.getDepartmentEmployees(1).subscribe((result) => {
        expect(result).toEqual([mockEmployee]);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/departments/1/employees`);
      expect(req.request.method).toBe('GET');
      req.flush([mockEmployee]);
    });

    it('should GET department employees with page and pageSize params', () => {
      service.getDepartmentEmployees(1, { page: 2, pageSize: 10 }).subscribe((result) => {
        expect(result).toEqual([mockEmployee]);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/departments/1/employees?page=2&pageSize=10`);
      expect(req.request.method).toBe('GET');
      req.flush([mockEmployee]);
    });
  });

  describe('Aggregates', () => {
    const mockAggregates: EmployeeAggregates = {
      totalEmployeeCount: 290,
      activeEmployeeCount: 290,
      terminatedEmployeeCount: 0,
      departmentCount: 16,
      departmentHeadcounts: [
        {
          departmentId: 1,
          departmentName: 'Engineering',
          groupName: 'Research and Development',
          activeEmployeeCount: 6,
        },
      ],
      tenureDistribution: {
        underOneYear: 32,
        oneToThreeYears: 58,
        threeToFiveYears: 71,
        fiveToTenYears: 89,
        tenPlusYears: 40,
      },
      payBandSummary: [
        { departmentGroup: 'Research and Development', averageRate: 32.65, minRate: 8.62, maxRate: 50.48 },
      ],
    };

    it('should GET employee aggregates', () => {
      service.getAggregates().subscribe((result) => {
        expect(result).toEqual(mockAggregates);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/aggregates`);
      expect(req.request.method).toBe('GET');
      req.flush(mockAggregates);
    });
  });

  describe('Department History', () => {
    // Employee 250 (Sheela Word) — verified against the local AdventureWorks DB
    const mockDepartmentHistory: EmployeeDepartmentHistory[] = [
      {
        departmentId: 5,
        departmentName: 'Purchasing',
        shiftId: 1,
        shiftName: 'Day',
        startDate: '2012-07-15',
        endDate: null,
      },
      {
        departmentId: 13,
        departmentName: 'Quality Assurance',
        shiftId: 1,
        shiftName: 'Day',
        startDate: '2011-07-31',
        endDate: '2012-07-14',
      },
      {
        departmentId: 4,
        departmentName: 'Marketing',
        shiftId: 1,
        shiftName: 'Day',
        startDate: '2011-02-25',
        endDate: '2011-07-30',
      },
    ];

    it('should GET department history for an employee', () => {
      service.getDepartmentHistory(250).subscribe((result) => {
        expect(result).toEqual(mockDepartmentHistory);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/250/department-history`);
      expect(req.request.method).toBe('GET');
      req.flush(mockDepartmentHistory);
    });
  });

  describe('Pay History', () => {
    // Employee 250 (Sheela Word) — verified against the local AdventureWorks DB
    const mockPayHistory: EmployeePayHistory[] = [
      { rateChangeDate: '2012-07-14', rate: 30.0, payFrequency: 2, payFrequencyLabel: 'Bi-Weekly' },
      { rateChangeDate: '2011-07-30', rate: 22.5, payFrequency: 2, payFrequencyLabel: 'Bi-Weekly' },
      { rateChangeDate: '2011-02-21', rate: 9.86, payFrequency: 2, payFrequencyLabel: 'Bi-Weekly' },
    ];

    it('should GET pay history for an employee', () => {
      service.getPayHistory(250).subscribe((result) => {
        expect(result).toEqual(mockPayHistory);
      });

      const req = httpTesting.expectOne(`${BASE_URL}/v1/employees/250/pay-history`);
      expect(req.request.method).toBe('GET');
      expect(req.request.context.get(SKIP_FORBIDDEN_TOAST)).toBe(true);
      req.flush(mockPayHistory);
    });
  });
});
