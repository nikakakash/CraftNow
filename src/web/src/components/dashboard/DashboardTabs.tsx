'use client';

interface Tab {
  key: string;
  label: string;
}

interface DashboardTabsProps {
  tabs: Tab[];
  activeTab: string;
  onTabChange: (key: string) => void;
}

export function DashboardTabs({ tabs, activeTab, onTabChange }: DashboardTabsProps) {
  return (
    <div className="flex gap-2 overflow-x-auto pb-2">
      {tabs.map((tab) => (
        <button
          key={tab.key}
          onClick={() => onTabChange(tab.key)}
          className={`px-4 py-2 rounded-xl border text-sm font-medium whitespace-nowrap transition-all duration-300 cursor-pointer ${
            activeTab === tab.key
              ? 'bg-amber-500/20 text-amber-400 border-amber-500/50'
              : 'bg-navy-800 text-slate-400 border-navy-600 hover:border-amber-500/30 hover:text-white'
          }`}
        >
          {tab.label}
        </button>
      ))}
    </div>
  );
}
