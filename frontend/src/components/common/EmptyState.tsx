interface Props {
  title: string;
  message: string;
  action?: { label: string; onClick: () => void };
}

export default function EmptyState({ title, message, action }: Props) {
  return (
    <div className="flex flex-col items-center justify-center py-20 gap-4 text-center">
      <div className="w-16 h-16 bg-gray-100 rounded-full flex items-center justify-center text-3xl">◯</div>
      <div>
        <h3 className="text-base font-semibold text-gray-900">{title}</h3>
        <p className="text-sm text-gray-500 mt-1 max-w-sm">{message}</p>
      </div>
      {action && (
        <button onClick={action.onClick} className="btn-primary mt-2">
          {action.label}
        </button>
      )}
    </div>
  );
}
