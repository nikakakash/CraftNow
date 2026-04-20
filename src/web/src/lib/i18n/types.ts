export type Locale = 'ka' | 'en' | 'ru';

export type TranslationDict = {
  [key: string]: string | TranslationDict;
};
