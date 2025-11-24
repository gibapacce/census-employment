import FiltersPanel from '../components/FiltersPanel';
import HeaderSummary from '../components/HeaderSummary';
import EmploymentTable from '../components/EmploymentTable';
import StatusBanner from '../components/StatusBanner';
import EmptyState from '../components/EmptyState';
import Loader from '../components/Loader';
import { useEmploymentSearch } from '../hooks/useEmploymentSearch';

export function EmploymentDashboard() {
    const {
        states,
        quarters,
        filters,
        updateFilters,
        search,
        refreshMetadata,
        isSearching,
        metaStatus,
        metaError,
        searchError,
        clearSearchError,
        results,
        didSearch,
        lastRunFilters,
    } = useEmploymentSearch();

    const isMetaLoading = metaStatus === 'loading';
    const isMetaError = metaStatus === 'error';
    const activeFilters = lastRunFilters ?? filters;

    if (isMetaError) {
        return (
            <main className="app-shell">
                <HeaderSummary states={states} filters={null} isLoading />
                <StatusBanner
                    message={metaError ?? 'Unable to load filters. Please try again.'}
                    variant="error"
                    onRetry={refreshMetadata}
                />
            </main>
        );
    }

    return (
        <main className="app-shell">
            <HeaderSummary
                states={states}
                filters={activeFilters}
                isLoading={isMetaLoading}
            />

            <section className="card">
                <FiltersPanel
                    states={states}
                    quarters={quarters}
                    filters={filters}
                    onFiltersChange={updateFilters}
                    onSearch={() => {
                        clearSearchError();
                        search();
                    }}
                    isBusy={isSearching}
                    isDisabled={isMetaLoading || !states.length}
                />
            </section>

            {searchError && (
                <StatusBanner
                    message={searchError}
                    variant="error"
                    onRetry={search}
                />
            )}

            <section className="card results-card">
                {isMetaLoading && !didSearch ? (
                    <Loader label="Loading filters" />
                ) : isSearching ? (
                    <Loader label="Fetching employment data" />
                ) : results.length === 0 && didSearch ? (
                    <EmptyState message="No employment records found for the selected filters. Try another quarter or state." />
                ) : (
                    <EmploymentTable
                        rows={results}
                        includeSexBreakdown={activeFilters.includeSexBreakdown}
                    />
                )}
            </section>
        </main>
    );
}

export default EmploymentDashboard;

