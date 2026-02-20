/** Entra app role -> SignalR group that the role's holders join. The role names are shared with the API. */
export const TEAM_GROUPS = {
  Sales: 'sales-team',
  Buyer: 'purchasing-team',
  HR: 'hr-team',
  Production: 'production-team',
} as const;

/** Holders of this role join every team group. */
export const ADMIN_ROLE = 'Admin';

export type TeamGroup = (typeof TEAM_GROUPS)[keyof typeof TEAM_GROUPS];
