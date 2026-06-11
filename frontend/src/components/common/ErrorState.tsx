interface Props {
  message: string;
  onRetry?: () => void;
}

export default function ErrorState({ message, onRetry }: Props) {
  return (
    <div className="flex flex-col items-center justify-center py-20 gap-4 text-center">
      <div className="w-16 h-16 bg-red-50 rounded-full flex items-center justify-center text-3xl">✕</div>
      <div>
        <h3 className="text-base font-semibold text-gray-900">Something went wrong</h3>
        <p className="text-sm text-red-600 mt-1 max-w-sm">{message}</p>
      </div>
      {onRetry && (
        <button onClick={onRetry} className="btn-secondary mt-2">
          Try again
        </button>
      )}
    </div>
  );
}
