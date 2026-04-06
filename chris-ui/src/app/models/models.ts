export interface ChatResponse {
  text: string;
  audio_url?: string;
  context?: ContextInfo;
}

export interface ContextInfo {
  used: number;
  max: number;
  pct: number;
  level: string;
}

export interface Message {
  id: number;
  role: string;
  content: string;
  timestamp: number;
  session_id: string;
}

export interface HealthStatus {
  status: string;
  memories: number;
  messages: number;
  llama_reachable: boolean;
  voice_file_present: boolean;
}

export interface Persona {
  name: string;
  personality_traits: string[];
  background: string;
  speaking_rules: string[];
  example_phrases: string[];
}

export interface AutoModePollResponse {
  message: string | null;
  audio_url?: string;
}
