import { Difficulty, ProgrammingLanguage, QuestKind } from './api.models';

export type SolutionFilter = 'Likes' | 'Used' | 'Mine';

export interface Solution {
  id: string;
  userId: string;
  displayName: string;
  avatarUrl: string | null;
  language: ProgrammingLanguage;
  code: string;
  similar: number;
  likes: number;
  likedByMe: boolean;
  comments: number;
  mine: boolean;
  createdAt: string;
}

export interface SolutionMentor {
  name: string | null;
  imageUrl: string | null;
  comment: string;
}

export interface NextQuest {
  questId: number;
  kind: QuestKind;
  difficulty: Difficulty | null;
  dayLevel: number | null;
  title: string;
}

export interface SolutionsPage {
  questId: number;
  questTitle: string;
  total: number;
  page: number;
  pageSize: number;
  items: Solution[];
  mine: Solution | null;
  mentor: SolutionMentor | null;
  nextQuests: NextQuest[];
  languages: ProgrammingLanguage[];
}

export interface SolutionLikeResponse {
  likes: number;
  liked: boolean;
}

export interface SolutionComment {
  id: number;
  userId: string;
  displayName: string;
  text: string;
  createdAt: string;
}
