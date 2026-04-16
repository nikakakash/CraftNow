interface EmptyStateProps {
  message: string;
  icon?: string;
}

export function EmptyState({ message, icon }: EmptyStateProps) {
  return (
    <div className="text-center py-12">
      {icon && <div className="text-5xl mb-4">{icon}</div>}
      <p className="text-stone-400 text-lg">{message}</p>
    </div>
  );
}
