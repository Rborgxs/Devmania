// DTOs da API (backend/src/Application/Dtos); enums chegam como texto.

export type ProgrammingLanguage = 'JavaScript' | 'Python' | 'CSharp';
export type Difficulty = 'Easy' | 'Medium' | 'Hard';
export type QuestKind = 'Daily' | 'Weekly';
export type League = 'Madeira' | 'Pedra' | 'Safira' | 'Rubi' | 'Ametista' | 'Diamante' | 'Cristal';
export type ErrorType = 'None' | 'Syntax' | 'Runtime' | 'Timeout' | 'WrongAnswer';
export type WeekDayStatus = 'Completed' | 'Available' | 'Missed' | 'Upcoming';
export type DayOfWeekName = 'Sunday' | 'Monday' | 'Tuesday' | 'Wednesday' | 'Thursday' | 'Friday' | 'Saturday';

// ---------- Conta e perfil ----------

export interface MasterTraitDto {
  icon: string;
  label: string;
}

export interface MasterDto {
  id: number;
  name: string;
  title: string;
  description: string;
  imageUrl: string;
  traits: MasterTraitDto[];
}

export interface PlayerLeagueDto {
  league: League | null;
  division: number | null;
  placementDone: boolean;
  ratingVisible: boolean;
  unlockedModes: GameModeName[];
  canJoinTournaments: boolean;
}

export type GameModeName = 'Fit' | 'Fix' | 'Style';

export interface PlayerRatingsDto {
  fit: number | null;
  fix: number | null;
  style: number | null;
  overall: number | null;
}

export interface PlayerMe {
  userId: string;
  userName: string;
  email: string;
  displayName: string;
  bio: string | null;
  preferredLanguage: ProgrammingLanguage;
  master: MasterDto | null;
  gold: number;
  jewels: number;
  league: PlayerLeagueDto;
  ratings: PlayerRatingsDto;
  streak: PlayerStreakDto | null;
  unreadInbox: number;
  // Id da skin equipada no manifest do jogo.
  skin: string;
}

export interface PlayerStreakDto {
  current: number;
  best: number;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  player: PlayerMe;
}

export interface RegisterRequest {
  email: string;
  code: string;
  password: string;
  userName: string;
  displayName: string;
  masterId: number | null;
}

export interface UserNameAvailability {
  userName: string;
  available: boolean;
  message: string | null;
}

export interface UpdatePlayerRequest {
  displayName?: string;
  bio?: string;
  preferredLanguage?: ProgrammingLanguage;
  masterId?: number;
}

// ---------- Prática ----------

export interface ExampleDto {
  input: string;
  output: string;
  explanation: string | null;
}

export interface QuestSummary {
  id: number;
  kind: QuestKind;
  difficulty: Difficulty | null;
  dayLevel: number | null;
  title: string;
  description: string;
  example: ExampleDto | null;
  goldReward: number;
  hintPrice: number;
  completed: boolean;
}

export interface WeekDay {
  date: string;
  dayOfWeek: DayOfWeekName;
  level: number;
  goldReward: number;
  questId: number | null;
  title: string | null;
  status: WeekDayStatus;
}

export interface TodayResponse {
  date: string;
  daily: QuestSummary[];
  weekly: QuestSummary | null;
  week: WeekDay[];
}

export interface PublicTestDto {
  order: number;
  inputJson: string;
  expectedJson: string;
}

export interface StarterDto {
  language: ProgrammingLanguage;
  functionName: string;
  starterCode: string;
}

export interface HintDto {
  order: number;
  price: number;
  unlocked: boolean;
  text: string | null;
}

export interface QuestDetail {
  id: number;
  kind: QuestKind;
  date: string;
  difficulty: Difficulty | null;
  dayLevel: number | null;
  title: string;
  description: string;
  rules: string[];
  restrictions: string[];
  examples: ExampleDto[];
  publicTests: PublicTestDto[];
  hiddenTestCount: number;
  starters: StarterDto[];
  hints: HintDto[];
  goldReward: number;
  playable: boolean;
  completed: boolean;
  startedAt: string | null;
  // Cronômetro do servidor: tempo já corrido e se está correndo agora.
  elapsedMs: number;
  running: boolean;
  finalDurationMs: number | null;
  likes: number;
  likedByMe: boolean;
  // Desafio semanal em projeto; vazio nas quests de um arquivo.
  files: QuestFile[];
}

export interface QuestFile {
  path: string;
  content: string;
  editable: boolean;
}

export interface QuestLikeResponse {
  likes: number;
  liked: boolean;
}

export interface StartQuestResponse {
  questId: number;
  startedAt: string;
  serverTime: string;
  elapsedMs: number;
  running: boolean;
}

export interface TestResult {
  order: number;
  hidden: boolean;
  passed: boolean;
  error: ErrorType;
  message: string | null;
  timeMs: number;
  inputJson: string | null;
  expectedJson: string | null;
  actualJson: string | null;
  logs: string[];
}

export interface RunResponse {
  compileError: boolean;
  message: string | null;
  passedTests: number;
  totalTests: number;
  tests: TestResult[];
}

export interface RewardDto {
  gold: number;
  goldBalance: number;
  durationSeconds: number;
  hintsUsed: number;
  goldSpentOnHints: number;
  freeTrainingGranted: boolean;
}

export interface SubmitResponse {
  passed: boolean;
  compileError: boolean;
  message: string | null;
  passedTests: number;
  totalTests: number;
  tests: TestResult[];
  reward: RewardDto | null;
  alreadyCompleted: boolean;
  finalDurationSeconds?: number | null;
  firstCompletion?: boolean;
}

export interface UnlockHintResponse {
  order: number;
  text: string;
  price: number;
  goldBalance: number;
}

export interface TerminalCommandResponse {
  command: string;
  accepted: boolean;
  output: string;
}

// ---------- Home: ofensiva, Tesouro e perfil ----------

export interface StreakCalendarDto {
  year: number;
  month: number;
  today: string;
  current: number;
  best: number;
  activeDays: string[];
  rewardDays: string[];
  nextRewardDate: string;
  rewardGold: number;
}

export type LedgerCurrency = 'Gold' | 'Jewel';

export interface LedgerItemDto {
  id: number;
  createdAt: string;
  currency: LedgerCurrency;
  amount: number;
  reason: string;
  description: string;
}

export interface LedgerPageDto {
  items: LedgerItemDto[];
  page: number;
  pageSize: number;
  total: number;
}

export interface ProfilePetDto {
  itemId: number;
  name: string;
  assetUrl: string | null;
  sad: boolean;
  lastCaredAt: string;
}

export interface PlayerProfileDto {
  userId: string;
  displayName: string;
  bio: string | null;
  skin: string;
  league: PlayerLeagueDto;
  guildTag: string | null;
  ratings: PlayerRatingsDto;
  wins: number;
  losses: number;
  questsSolved: number;
  streak: PlayerStreakDto;
  master: MasterDto | null;
  masterSince: string;
  pet: ProfilePetDto | null;
  createdAt: string;
}

// Busca de jogador pelo @nome: perfil público e a relação com quem buscou.
export type PlayerRelation = 'None' | 'Friend' | 'Outgoing' | 'Incoming' | 'Self';

export interface PlayerLookupDto {
  profile: PlayerProfileDto;
  userName: string;
  guildName: string | null;
  relation: PlayerRelation;
  // Com convite pendente: o id da amizade (para aceitar).
  friendshipId: string | null;
}

export interface HeadToHeadDto {
  myWins: number;
  theirWins: number;
}

export interface FriendProfileDto {
  profile: PlayerProfileDto;
  guildName: string | null;
  presence: 'Online' | 'InDuel' | 'Offline';
  where: string | null;
  lastSeenAt: string | null;
  friendsSince: string;
  winRate: number | null;
  headToHead: HeadToHeadDto;
}

export interface PlayerSettingsDto {
  mentorTips: boolean;
  invites: boolean;
  events: boolean;
  petCare: boolean;
}
