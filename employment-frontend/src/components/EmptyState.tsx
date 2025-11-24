interface EmptyStateProps {
    title?: string;
    message: string;
}

export function EmptyState({
    title = 'No data found',
    message,
}: EmptyStateProps) {
    return (
        <div className="empty-state" role="status" aria-live="polite">
            <h3>{title}</h3>
            <p>{message}</p>
        </div>
    );
}

export default EmptyState;

