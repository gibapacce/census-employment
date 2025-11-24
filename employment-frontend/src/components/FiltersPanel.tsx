import {
    type ChangeEvent,
    type FormEvent,
    useEffect,
    useMemo,
    useRef,
    useState,
} from 'react';
import type { EmploymentFilters, StateCode } from '../types/employment';

interface FiltersPanelProps {
    states: StateCode[];
    quarters: string[];
    filters: EmploymentFilters;
    onFiltersChange: (partial: Partial<EmploymentFilters>) => void;
    onSearch: () => void;
    isBusy: boolean;
    isDisabled: boolean;
}

const DEFAULT_AGGREGATE = 'ALL';

function MultiSelectDropdown({
    states,
    selected,
    onChange,
    disabled,
}: {
    states: StateCode[];
    selected: string[];
    onChange: (next: string[]) => void;
    disabled: boolean;
}) {
    const [open, setOpen] = useState(false);
    const containerRef = useRef<HTMLDivElement | null>(null);

    const aggregateCode =
        states.find((state) => state.isAggregate)?.code ?? DEFAULT_AGGREGATE;

    const orderedStates = useMemo(() => {
        return [...states].sort((a, b) => {
            if (a.isAggregate && !b.isAggregate) return -1;
            if (!a.isAggregate && b.isAggregate) return 1;
            return a.name.localeCompare(b.name);
        });
    }, [states]);

    const summaryLabel = useMemo(() => {
        if (
            selected.length === 0 ||
            selected.some((code) => code === aggregateCode)
        ) {
            return 'All States';
        }

        if (selected.length === 1) {
            const state = states.find((item) => item.code === selected[0]);
            return state ? state.name : '1 state selected';
        }

        if (selected.length === 2) {
            const first = states.find((s) => s.code === selected[0])?.name;
            const second = states.find((s) => s.code === selected[1])?.name;
            return `${first ?? 'State'}, ${second ?? 'State'}`;
        }

        return `${selected.length} states selected`;
    }, [aggregateCode, selected, states]);

    const toggleState = (code: string) => {
        if (disabled) return;

        if (code === aggregateCode) {
            onChange([aggregateCode]);
            setOpen(false);
            return;
        }

        const next = new Set(selected);
        next.delete(aggregateCode);

        if (next.has(code)) {
            next.delete(code);
        } else {
            next.add(code);
        }

        const values = Array.from(next);
        onChange(values.length ? values : [aggregateCode]);
    };

    const closeOnOutsideClick = (event: MouseEvent) => {
        if (
            containerRef.current &&
            !containerRef.current.contains(event.target as Node)
        ) {
            setOpen(false);
        }
    };

    useEffect(() => {
        document.addEventListener('mousedown', closeOnOutsideClick);
        return () => document.removeEventListener('mousedown', closeOnOutsideClick);
    }, []);

    return (
        <div className="multi-select" ref={containerRef}>
            <label htmlFor="state-select">State(s)</label>
            <button
                type="button"
                id="state-select"
                className="multi-select__trigger"
                aria-haspopup="listbox"
                aria-expanded={open}
                onClick={() => setOpen((prev) => !prev)}
                disabled={disabled}
            >
                {summaryLabel}
            </button>
            {open && (
                <div className="multi-select__panel" role="listbox" aria-multiselectable>
                    {orderedStates.map((state) => (
                        <label key={state.code} className="multi-select__option">
                            <input
                                type="checkbox"
                                checked={selected.includes(state.code)}
                                onChange={() => toggleState(state.code)}
                            />
                            <span>
                                {state.name}
                                {!state.isAggregate && (
                                    <span className="muted"> ({state.abbreviation})</span>
                                )}
                            </span>
                        </label>
                    ))}
                </div>
            )}
        </div>
    );
}

export function FiltersPanel({
    states,
    quarters,
    filters,
    onFiltersChange,
    onSearch,
    isBusy,
    isDisabled,
}: FiltersPanelProps) {
    const aggregateCode =
        states.find((state) => state.isAggregate)?.code ?? DEFAULT_AGGREGATE;

    const handleStateChange = (stateCodes: string[]) => {
        onFiltersChange({
            stateCodes: stateCodes.length ? stateCodes : [aggregateCode],
        });
    };

    const handleQuarterChange = (event: ChangeEvent<HTMLSelectElement>) => {
        onFiltersChange({ quarter: event.target.value });
    };

    const handleSexToggle = (event: ChangeEvent<HTMLInputElement>) => {
        onFiltersChange({ includeSexBreakdown: event.target.checked });
    };

    const handleSubmit = (event: FormEvent) => {
        event.preventDefault();
        onSearch();
    };

    return (
        <form className="filters-panel" onSubmit={handleSubmit}>
            <MultiSelectDropdown
                states={states}
                selected={filters.stateCodes}
                onChange={handleStateChange}
                disabled={isDisabled}
            />

            <div className="filter-field">
                <label htmlFor="quarter-select">Quarter</label>
                <select
                    id="quarter-select"
                    value={filters.quarter}
                    onChange={handleQuarterChange}
                    disabled={isDisabled}
                >
                    {quarters.map((quarter) => (
                        <option key={quarter} value={quarter}>
                            {quarter}
                        </option>
                    ))}
                </select>
            </div>

            <div className="filter-field checkbox-field">
                <input
                    type="checkbox"
                    id="sex-toggle"
                    checked={filters.includeSexBreakdown}
                    onChange={handleSexToggle}
                    disabled={isDisabled}
                />
                <label htmlFor="sex-toggle">Breakdown by sex</label>
            </div>

            <button type="submit" className="search-btn" disabled={isDisabled}>
                {isBusy ? 'Searching…' : 'Search'}
            </button>
        </form>
    );
}

export default FiltersPanel;

