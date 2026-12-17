export type SignupStep =
  | 'welcome'
  | 'verification'
  | 'password'
  | 'master'
  | 'confirmation';

export interface SignupData {
  authProvider: 'google' | 'github' | null;
  email: string;
  verificationCode: string;
  password: string;
  /** Id numérico do mestre na API (GET /api/v1/masters). */
  masterId: number | null;
  name: string;
  username: string;
}
