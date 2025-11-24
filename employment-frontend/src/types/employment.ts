export interface StateCode {
    code: string;
    name: string;
    abbreviation: string;
    isAggregate: boolean;
}

export interface EmploymentData {
    stateCode: string;
    stateName: string;
    quarter: string;
    total: number;
    male?: number | null;
    female?: number | null;
}

export interface EmploymentFilters {
    stateCodes: string[];
    quarter: string;
    includeSexBreakdown: boolean;
}

export interface EmploymentRequest extends EmploymentFilters { }

