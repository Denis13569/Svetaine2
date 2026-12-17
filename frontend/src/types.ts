export type Role = 'administrator' | 'manager' | 'technician';
export type LinkMap = Record<string, { href: string }>;
export interface Paged<T> {
  items: T[]; page: number; pageSize: number; total: number; totalPages: number; links: LinkMap;
}
export interface Park {
  id: number; name: string; location: string; description: string;
  status: 'active' | 'planned' | 'inactive'; createdAt: string; links: LinkMap;
}
export interface Turbine {
  id: number; parkId: number; name: string; manufacturer: string; model: string;
  ratedPowerKw: number; status: 'operating' | 'stopped' | 'maintenance';
  createdAt: string; links: LinkMap;
}
export interface Fault {
  id: number; parkId: number; turbineId: number; title: string; description: string;
  priority: 'low' | 'medium' | 'high' | 'critical';
  status: 'new' | 'in_progress' | 'resolved' | 'closed';
  reportedAt: string; links: LinkMap;
}
export interface ParkSummary {
  parkId: number; parkName: string; totalTurbines: number;
  operatingTurbines: number; totalFaults: number; activeFaults: number; criticalFaults: number;
}
export interface AuthTokens {
  accessToken: string; refreshToken: string; tokenType: string; expiresInSeconds: number;
  role: Role; userId: number;
}
export interface Profile {
  id: number; displayName: string; email: string; role: Role;
  isActive: boolean; parkIds: number[];
}
export interface UserListItem { id: number; email: string; displayName: string; role: Role; isActive: boolean; }
export interface Member { userId: number; email: string; displayName: string; role: Role; }
export const roleNames: Record<Role, string> = {
  administrator: 'Administratorius', manager: 'Parko valdytojas', technician: 'Technikas'
};
export const parkStatuses = { active: 'Aktyvus', planned: 'Planuojamas', inactive: 'Neaktyvus' } as const;
export const turbineStatuses = { operating: 'Veikianti', stopped: 'Sustabdyta', maintenance: 'Prižiūrima' } as const;
export const faultStatuses = { new: 'Naujas', in_progress: 'Vykdomas', resolved: 'Išspręstas', closed: 'Uždarytas' } as const;
export const priorities = { low: 'Žemas', medium: 'Vidutinis', high: 'Aukštas', critical: 'Kritinis' } as const;
