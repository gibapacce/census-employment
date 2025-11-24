import type { EmploymentData } from '../types/employment';

interface EmploymentTableProps {
    rows: EmploymentData[];
    includeSexBreakdown: boolean;
}

const numberFormatter = new Intl.NumberFormat('en-US');

function formatValue(value?: number | null) {
    if (typeof value === 'number') {
        return numberFormatter.format(value);
    }

    return '—';
}

export function EmploymentTable({
    rows,
    includeSexBreakdown,
}: EmploymentTableProps) {
    if (!rows.length) {
        return null;
    }

    return (
        <div className="table-wrapper" role="region" aria-live="polite">
            <table className="employment-table">
                <thead>
                    <tr>
                        <th scope="col">State</th>
                        {includeSexBreakdown && <th scope="col">Male</th>}
                        {includeSexBreakdown && <th scope="col">Female</th>}
                        <th scope="col">Total employment</th>
                    </tr>
                </thead>
                <tbody>
                    {rows.map((row) => (
                        <tr key={row.stateCode}>
                            <th scope="row">
                                <div className="state-cell">
                                    <span className="state-cell__name">{row.stateName}</span>
                                    <span className="state-cell__code">{row.stateCode}</span>
                                </div>
                            </th>
                            {includeSexBreakdown && <td>{formatValue(row.male)}</td>}
                            {includeSexBreakdown && <td>{formatValue(row.female)}</td>}
                            <td>{formatValue(row.total)}</td>
                        </tr>
                    ))}
                </tbody>
            </table>
        </div>
    );
}

export default EmploymentTable;

