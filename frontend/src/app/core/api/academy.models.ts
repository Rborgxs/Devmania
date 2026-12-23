import { Difficulty, ExampleDto, PublicTestDto, TestResult } from './api.models';
import { Topic, TopicStat } from './mentor.models';

export interface AcademyTopic {
  topic: Topic;
  label: string;
  easy: number;
  medium: number;
  hard: number;
}

export interface DifficultyPrice {
  difficulty: Difficulty;
  pricePerQuestion: number;
}

export interface FreeCredit {
  id: string;
  difficulty: Difficulty;
  createdAt: string;
}

export interface TrainingSessionSummary {
  id: string;
  topic: Topic;
  difficulty: Difficulty;
  questionCount: number;
  solved: number;
  fromMentor: boolean;
  startedAt: string;
  finishedAt: string | null;
}

export interface AcademyOverview {
  topics: AcademyTopic[];
  prices: DifficultyPrice[];
  allowedCounts: number[];
  freeCredits: FreeCredit[];
  sessions: TrainingSessionSummary[];
}

export interface StartTrainingRequest {
  topic: Topic;
  difficulty?: Difficulty;
  count?: number;
  freeCreditId?: string;
}

export interface TrainingItem {
  order: number;
  problemId: number;
  title: string;
  description: string;
  examples: ExampleDto[];
  publicTests: PublicTestDto[];
  hiddenTestCount: number;
  functionName: string;
  starterCode: string;
  solved: boolean;
  attempts: number;
  startedAt: string | null;
  // As 3 orientações da ajuda: 1) a função ou método, 2) a estrutura, 3) o esqueleto.
  hints?: string[];
}

export interface TrainingSession {
  id: string;
  topic: Topic;
  topicLabel: string;
  difficulty: Difficulty;
  questionCount: number;
  fromMentor: boolean;
  startedAt: string;
  finishedAt: string | null;
  items: TrainingItem[];
  abandonedAt?: string | null;
}

export interface TrainingSubmitResponse {
  passed: boolean;
  compileError: boolean;
  message: string | null;
  passedTests: number;
  totalTests: number;
  tests: TestResult[];
  sessionFinished: boolean;
  nextOrder: number | null;
}

export interface DailyAttempts {
  date: string;
  attempts: number;
  successes: number;
}

export interface PlayerStats {
  topics: TopicStat[];
  daily: DailyAttempts[];
}

