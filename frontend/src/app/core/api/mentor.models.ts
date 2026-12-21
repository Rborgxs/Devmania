export type Topic = 'Arrays' | 'Strings' | 'Objects' | 'StacksQueues' | 'Recursion' | 'Math';
export type AdviceKind = 'Start' | 'Train' | 'Review' | 'Complexity' | 'RunFirst' | 'LevelUp';
export type MentorQuestion = 'WhyFailed' | 'ImproveTime' | 'WhatNext';
export type ErrorType = 'None' | 'Syntax' | 'Runtime' | 'Timeout' | 'WrongAnswer';

export interface MentorAdvice {
  kind: AdviceKind;
  topic: Topic | null;
  text: string;
  link: string | null;
}

export interface TopicStat {
  topic: Topic;
  label: string;
  attempts: number;
  successes: number;
  successRate: number;
  avgDurationMs: number;
  lastPracticedAt: string | null;
  topError: ErrorType;
}

export interface MentorToday {
  date: string;
  masterName: string | null;
  masterImageUrl: string | null;
  advice: MentorAdvice[];
  freeTrainings: number;
  topics: TopicStat[];
}

export interface MentorChatAnswer {
  question: MentorQuestion;
  text: string;
  link: string | null;
}

export const MENTOR_QUESTIONS: { key: MentorQuestion; label: string }[] = [
  { key: 'WhyFailed', label: 'Por que meu código falhou?' },
  { key: 'ImproveTime', label: 'Como melhorar o tempo?' },
  { key: 'WhatNext', label: 'O que estudar agora?' }
];
