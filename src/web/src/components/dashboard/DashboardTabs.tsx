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
    <div className="flex gap-0 border-b border-[#e8e2d6] dark:border-stone-700/50 mb-5">
      {tabs.map((tab) => (
        <button
          key={tab.key}
          onClick={() => onTabChange(tab.key)}
          className={`px-5 py-2.5 text-sm font-medium whitespace-nowrap transition-all duration-200 cursor-pointer border-b-2 -mb-px ${
            activeTab === tab.key
              ? 'text-stone-900 dark:text-stone-100 font-semibold border-stone-900 dark:border-stone-100'
              : 'text-stone-400 dark:text-stone-500 border-transparent hover:text-stone-600 dark:hover:text-stone-300'
          }`}
        >
          {tab.label}
        </button>
      ))}
    </div>
  );
}
