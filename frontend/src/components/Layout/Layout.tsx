import { ReactNode } from 'react';
import Sidebar from './Sidebar';
import Header from './Header';

interface Props { children: ReactNode; }

export default function Layout({ children }: Props) {
  return (
    <div className="flex h-screen bg-gray-50 overflow-hidden">
      <Sidebar />
      <div className="flex-1 flex flex-col overflow-hidden">
        <Header />
        <main className="flex-1 overflow-y-auto p-6">
          {children}
        </main>
      </div>
    </div>
  );
}
