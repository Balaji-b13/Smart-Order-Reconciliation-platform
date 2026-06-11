type Variant = 'success' | 'warning' | 'error' | 'info' | 'neutral';

function getVariant(value: string): Variant {
  const v = value.toLowerCase();
  if (['delivered', 'success', 'resolved', 'healthy'].includes(v)) return 'success';
  if (['pending', 'processing', 'investigating', 'degraded', 'partialsucc', 'partialsuccess'].includes(v)) return 'warning';
  if (['failed', 'cancelled', 'refunded', 'unhealthy', 'duplicate', 'amountmismatch', 'statusmismatch'].includes(v)) return 'error';
  if (['missing', 'open'].includes(v)) return 'info';
  return 'neutral';
}

const variantClasses: Record<Variant, string> = {
  success: 'bg-green-100 text-green-800',
  warning: 'bg-yellow-100 text-yellow-800',
  error:   'bg-red-100 text-red-800',
  info:    'bg-blue-100 text-blue-800',
  neutral: 'bg-gray-100 text-gray-700',
};

const labels: Record<string, string> = {
  AmountMismatch: 'Amount Mismatch',
  StatusMismatch: 'Status Mismatch',
  PartialSuccess: 'Partial Success',
  MerchantWebsite: 'Merchant Web',
};

export default function StatusBadge({ value }: { value: string }) {
  const variant = getVariant(value);
  const display = labels[value] ?? value;
  return (
    <span className={`badge ${variantClasses[variant]}`}>
      {display}
    </span>
  );
}
