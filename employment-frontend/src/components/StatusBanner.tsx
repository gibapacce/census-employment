interface StatusBannerProps {
    message: string;
    variant?: 'error' | 'info';
    onRetry?: () => void;
}

export function StatusBanner({
    message,
    variant = 'info',
    onRetry,
}: StatusBannerProps) {
    return (
        <div className={`status-banner status-banner--${variant}`} role="alert">
            <span>{message}</span>
            {onRetry && (
                <button type="button" onClick={onRetry} className="status-banner__retry">
                    Retry
                </button>
            )}
        </div>
    );
}

export default StatusBanner;

