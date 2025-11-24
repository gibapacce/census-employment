import type { EmploymentFilters, StateCode } from '../types/employment';

interface HeaderSummaryProps {
    states: StateCode[];
    filters: EmploymentFilters | null;
    isLoading: boolean;
}

function buildStateLabel(
    stateCodes: string[],
    states: StateCode[],
): string {
    if (!stateCodes.length) {
        return 'All States';
    }

    const stateMap = new Map(states.map((state) => [state.code, state]));

    if (stateCodes.some((code) => stateMap.get(code)?.isAggregate)) {
        return 'All States';
    }

    const names = stateCodes
        .map((code) => stateMap.get(code)?.name ?? code)
        .filter(Boolean);

    if (!names.length) {
        return 'All States';
    }

    if (names.length <= 2) {
        return names.join(', ');
    }

    const [first, second, ...rest] = names;
    return `${first}, ${second} +${rest.length} more`;
}

export function HeaderSummary({
    states,
    filters,
    isLoading,
}: HeaderSummaryProps) {
    const stateLabel = buildStateLabel(filters?.stateCodes ?? [], states);
    const quarterLabel = filters?.quarter ?? '—';

    return (
        <header className="page-header" aria-live="polite">
            <p className="eyebrow">Employment overview</p>
            <h1>
                Employment for{' '}
                <span className="highlight">
                    {isLoading ? 'All States' : stateLabel}
                </span>{' '}
                on{' '}
                <span className="highlight">
                    {isLoading ? 'loading quarter' : quarterLabel}
                </span>
            </h1>
        </header>
    );
}

export default HeaderSummary;

