import {
    type Dispatch,
    type SetStateAction,
    useCallback,
    useEffect,
    useMemo,
    useRef,
    useState,
} from 'react';
import { fetchQuarters, fetchStates, searchEmployment } from '../api/employmentApi';
import type { EmploymentData, EmploymentFilters, StateCode } from '../types/employment';

type MetaStatus = 'loading' | 'ready' | 'error';

interface UseEmploymentSearchResult {
    states: StateCode[];
    quarters: string[];
    filters: EmploymentFilters;
    setFilters: Dispatch<SetStateAction<EmploymentFilters>>;
    updateFilters: (partial: Partial<EmploymentFilters>) => void;
    search: () => Promise<void>;
    refreshMetadata: () => Promise<void>;
    isSearching: boolean;
    metaStatus: MetaStatus;
    metaError: string | null;
    searchError: string | null;
    clearSearchError: () => void;
    results: EmploymentData[];
    didSearch: boolean;
    lastRunFilters: EmploymentFilters | null;
}

const DEFAULT_QUARTER = '2023-Q4';
const DEFAULT_ALL_CODE = 'ALL';

function normalizeFilters(
    candidate: EmploymentFilters,
    availableStates: StateCode[],
    availableQuarters: string[],
): EmploymentFilters {
    const aggregateCode =
        availableStates.find((state) => state.isAggregate)?.code ?? DEFAULT_ALL_CODE;

    const validCodes = new Map(
        availableStates.map((state) => [state.code.toUpperCase(), state.code]),
    );

    const cleaned = candidate.stateCodes
        .map((code) => code.trim().toUpperCase())
        .filter((code) => validCodes.has(code));

    let selectedCodes: string[];

    if (cleaned.length === 0 || cleaned.includes(aggregateCode.toUpperCase())) {
        selectedCodes = [aggregateCode];
    } else {
        selectedCodes = Array.from(new Set(cleaned)).map(
            (code) => validCodes.get(code) ?? code,
        );
    }

    const defaultQuarter = availableQuarters[0] ?? DEFAULT_QUARTER;
    const quarter = availableQuarters.includes(candidate.quarter)
        ? candidate.quarter
        : defaultQuarter;

    return {
        stateCodes: selectedCodes,
        quarter,
        includeSexBreakdown: candidate.includeSexBreakdown,
    };
}

export function useEmploymentSearch(): UseEmploymentSearchResult {
    const [states, setStates] = useState<StateCode[]>([]);
    const [quarters, setQuarters] = useState<string[]>([]);
    const [filters, setFilters] = useState<EmploymentFilters>({
        stateCodes: [],
        quarter: '',
        includeSexBreakdown: false,
    });
    const [results, setResults] = useState<EmploymentData[]>([]);
    const [metaStatus, setMetaStatus] = useState<MetaStatus>('loading');
    const [metaError, setMetaError] = useState<string | null>(null);
    const [searchError, setSearchError] = useState<string | null>(null);
    const [isSearching, setIsSearching] = useState(false);
    const [didSearch, setDidSearch] = useState(false);
    const [lastRunFilters, setLastRunFilters] = useState<EmploymentFilters | null>(null);

    const aggregateCode = useMemo(
        () => states.find((state) => state.isAggregate)?.code ?? DEFAULT_ALL_CODE,
        [states],
    );

    const ensureFilters = useCallback(
        (candidate: EmploymentFilters, availableStates?: StateCode[]) =>
            normalizeFilters(candidate, availableStates ?? states, quarters),
        [quarters, states],
    );

    const performSearch = useCallback(
        async (
            overrides?: EmploymentFilters,
            options?: { states?: StateCode[]; quarters?: string[] },
        ) => {
            const availableStates = options?.states ?? states;
            const availableQuarters = options?.quarters ?? quarters;

            if (!availableStates.length || !availableQuarters.length) {
                return;
            }

            const activeFilters = normalizeFilters(
                overrides ?? filters,
                availableStates,
                availableQuarters,
            );

            setIsSearching(true);
            setSearchError(null);

            try {
                const data = await searchEmployment(activeFilters);
                setResults(data);
                setLastRunFilters(activeFilters);
                setDidSearch(true);
            } catch (error) {
                const message = error instanceof Error ? error.message : 'Unexpected error fetching employment data.';
                setSearchError(message);
            } finally {
                setIsSearching(false);
            }
        },
        [filters, quarters, states],
    );

    const initialize = useCallback(async () => {
        setMetaStatus('loading');
        setMetaError(null);

        try {
            const [statesResponse, quartersResponse] = await Promise.all([
                fetchStates(),
                fetchQuarters(),
            ]);

            const resolvedStates = statesResponse;
            const resolvedQuarters = quartersResponse.length
                ? quartersResponse
                : [DEFAULT_QUARTER];

            setStates(resolvedStates);
            setQuarters(resolvedQuarters);

            const aggregate =
                resolvedStates.find((state) => state.isAggregate)?.code ?? aggregateCode;

            const initialFilters = normalizeFilters(
                {
                    stateCodes: [aggregate],
                    quarter: resolvedQuarters[0] ?? DEFAULT_QUARTER,
                    includeSexBreakdown: false,
                },
                resolvedStates,
                resolvedQuarters,
            );

            setFilters(initialFilters);
            setMetaStatus('ready');

            await performSearch(initialFilters, {
                states: resolvedStates,
                quarters: resolvedQuarters,
            });
        } catch (error) {
            const message = error instanceof Error ? error.message : 'Failed to load filters.';
            setMetaError(message);
            setMetaStatus('error');
        }
    }, [aggregateCode, performSearch]);

    const hasInitializedRef = useRef(false);

    useEffect(() => {
        if (hasInitializedRef.current) {
            return;
        }
        hasInitializedRef.current = true;
        void initialize();
    }, [initialize]);

    const updateFilters = useCallback(
        (partial: Partial<EmploymentFilters>) => {
            setFilters((prev) => {
                const next = { ...prev, ...partial };

                // Ensure that clearing state selection defaults to "All States".
                if (!next.stateCodes.length) {
                    next.stateCodes = [aggregateCode];
                }

                return ensureFilters(next);
            });
        },
        [aggregateCode, ensureFilters],
    );

    const refreshMetadata = useCallback(async () => {
        await initialize();
    }, [initialize]);

    const clearSearchError = useCallback(() => setSearchError(null), []);

    return {
        states,
        quarters,
        filters,
        setFilters,
        updateFilters,
        search: performSearch,
        refreshMetadata,
        isSearching,
        metaStatus,
        metaError,
        searchError,
        clearSearchError,
        results,
        didSearch,
        lastRunFilters,
    };
}

export type { EmploymentFilters };

