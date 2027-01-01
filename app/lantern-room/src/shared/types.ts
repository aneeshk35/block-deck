export interface TimedWord { text: string; start: number; end: number }
export interface TimedLine { text: string; start: number; end: number; words: TimedWord[] }
