# Memory System Specification

This document defines the complete memory extraction and persistence system. **Every rule and regex pattern must be ported exactly as specified.**

## Core Rules

### Allowed Memory Keys
Only these exact keys may be stored. Any extracted key not in this list must be discarded.

```
Identity:
NAME, NICKNAME, AGE, BIRTHDAY, GENDER, PRONOUNS, NATIONALITY, ETHNICITY

Location:
CITY, TOWN, NEIGHBORHOOD, STATE, COUNTRY, LOCATION, HOMETOWN, TIMEZONE

Work & Education:
JOB, OCCUPATION, PROFESSION, ROLE, COMPANY, EMPLOYER, INDUSTRY, FIELD,
SCHOOL, UNIVERSITY, COLLEGE, DEGREE, MAJOR, GRADUATION_YEAR,
CAREER_GOAL, WORK_STYLE, WORK_HOURS, REMOTE, COWORKER, BOSS

Relationships & Family:
PARTNER, SPOUSE, BOYFRIEND, GIRLFRIEND, RELATIONSHIP_STATUS,
KIDS, CHILDREN, CHILD_NAME, CHILD_AGE,
PARENT, MOM, DAD, SIBLING, SIBLINGS, BROTHER, SISTER,
GRANDPARENT, FRIEND, BEST_FRIEND, FAMILY, LIVING_WITH

Pets:
PET, PETS, DOG, CAT, PET_NAME, PET_BREED

Interests & Hobbies:
HOBBY, HOBBIES, INTEREST, INTERESTS, PASSION, PASTIME,
SPORT, SPORTS_TEAM, EXERCISE, FITNESS, WORKOUT,
MUSIC, MUSIC_GENRE, FAVORITE_BAND, FAVORITE_ARTIST, INSTRUMENT,
BOOK, FAVORITE_BOOK, FAVORITE_AUTHOR, GENRE,
MOVIE, FAVORITE_MOVIE, FAVORITE_SHOW, TV_SHOW,
GAME, VIDEO_GAME, BOARD_GAME,
TRAVEL, FAVORITE_PLACE, BUCKET_LIST, VISITED,
CREATIVE, ART, WRITING, PHOTOGRAPHY, COOKING, CRAFTS,
COLLECTION, VOLUNTEERING, CAUSE

Food & Drink:
FOOD, FAVORITE_FOOD, CUISINE, DIETARY, DIET, ALLERGY, VEGETARIAN,
VEGAN, DRINK, COFFEE, ALCOHOL

Personality & Values:
PERSONALITY, VALUE, VALUES, BELIEF, RELIGION, POLITICS,
STRENGTH, WEAKNESS, FEAR, DREAM, GOAL, AMBITION,
LOVE_LANGUAGE, COMMUNICATION_STYLE, INTROVERT, EXTROVERT

Health & Wellbeing:
HEALTH, CONDITION, MEDICATION, THERAPY, MENTAL_HEALTH,
SLEEP, SLEEP_SCHEDULE, ENERGY, STRESS, MOOD, EMOTION

Life circumstances:
LIVING_SITUATION, HOME, RENT, OWN, ROOMMATE,
INCOME, FINANCIAL_GOAL, DEBT, SAVINGS,
CAR, TRANSPORT, COMMUTE,
LANGUAGE, LANGUAGES_SPOKEN

Current context:
CURRENT_PROJECT, CURRENT_CHALLENGE, CURRENT_GOAL, RECENT_EVENT,
UPCOMING_EVENT, ANNIVERSARY, WEDDING, MOVING, NEW_JOB

Meta:
LAST_SEEN, FIRST_CONVERSATION, NOTE
```

---

## Key Normalization
All keys are normalized before storage:
```csharp
public static string NormalizeKey(string key)
{
    key = key.Trim()
        .Replace(' ', '_')
        .Replace('-', '_')
        .ToUpperInvariant();
    
    return new string(key.Where(c => char.IsLetterOrDigit(c) || c == '_').ToArray());
}
```

---

## Value Validation
A memory value is valid only if **all** these conditions are true:
1. Length between 1 and 80 characters
2. Does not contain sentence markers: `I`, `my`, `me`, `we`, `our`, `you`, `your`, `he`, `she`, `they`, `is a`, `are a`, `was a`, `Actually`, `Well`, `So`, `But`
3. Fewer than 2 commas
4. Does not end with period when longer than 20 characters

---

## Storage Limits
✅ Maximum 100 total memories
✅ When limit reached: oldest non-core keys are deleted first
✅ Core keys: `NAME`, `LAST_SEEN` are never automatically deleted
✅ Atomic write pattern: write to `memories.json.tmp` then rename to `memories.json`

---

## Rule Based Extraction Patterns
These regex patterns must be implemented **exactly** in C# using `System.Text.RegularExpressions`. Patterns are matched in order. First match wins.

| Category | C# Regex Pattern | Extracted Key |
|----------|------------------|---------------|
| **Name** | `@"my name(?:'s| is) ([A-Za-z]+)"` | NAME |
| | `@"(?:call me|i'm called|i go by) ([A-Za-z]+)"` | NAME |
| | `@"i'm ([A-Z][a-z]{1,20}) (?:and|but|so|,)"` | NAME |
| **Nickname** | `@"(?:everyone calls me|people call me|friends call me|my nickname is) ([A-Za-z]+)"` | NICKNAME |
| **Age** | `@"\bi(?:'m| am) (\d{1,3})(?: years? old)?"` | AGE |
| | `@"i(?:'m| am) turning (\d{1,3})"` | AGE |
| **Birthday** | `@"(?:my birthday is|born on|born in) ((?:january|february|march|april|may|june|july|august|september|october|november|december)[^,\.]{0,20})"` | BIRTHDAY |
| **Job** | `@"i(?:'m| am) a(?:n)? ([\w]+(?: [\w]+){0,3}) (?:by profession|by trade|for work|for a living)"` | JOB |
| | `@"i work(?:ed)? as a(?:n)? ([\w]+(?: [\w]+){0,2})"` | JOB |
| **Company** | `@"i work (?:at|for) ([A-Z][A-Za-z0-9\s&]{1,30}?)(?:\.|,|$| as| and)"` | COMPANY |
| **City** | `@"i(?:'m| am) (?:currently |now )?(?:living|based|located|staying|situated) in ([A-Z][a-zA-Z\s]{1,30}?)(?:\.|,|$)"` | CITY |
| | `@"i live(?:d)? in ([A-Z][a-zA-Z\s]{1,30}?)(?:\.|,|$)"` | CITY |
| **Hometown** | `@"(?:grew up in|raised in|my hometown is|originally from) ([A-Z][a-zA-Z\s]{1,30}?)(?:\.|,|$)"` | HOMETOWN |
| **School** | `@"i(?:'m| am) (?:studying|enrolled) at ([A-Z][a-zA-Z\s]{1,40}?)(?:\.|,|$)"` | SCHOOL |
| **Major** | `@"(?:studying|majoring in|i study|my major is|my degree is (?:in)?) ([\w\s]{3,30}?)(?:\.|,|$)"` | MAJOR |
| **Relationship Status** | Pattern matching for: single, married, engaged, divorced, separated, in a relationship, widowed | RELATIONSHIP_STATUS |
| **Partner** | `@"my (?:wife|husband|spouse|partner|girlfriend|boyfriend)(?:'s name)? is ([A-Za-z]+)"` | PARTNER |
| **Kids** | `@"i have (\w+) (?:kids|children|sons|daughters)"` | KIDS |
| **Pets** | `@"my (?:dog|cat|rabbit|hamster|fish|bird|turtle|snake|lizard|guinea pig)(?:'s name)? is ([A-Za-z]+)"` | PET_NAME |
| **Hobby** | `@"(?:i love|i enjoy|i like|i'm into|i'm passionate about) ([\w\s]{2,30}?)(?:\.|,|$| and | but )"` | HOBBY |
| **Music** | `@"(?:i love|i listen to|i'm into|i like) ([\w\s]{2,25}?) (?:music|songs|bands?|artists?)"` | MUSIC |
| **Food** | `@"my favorite food is ([\w\s]{2,25}?)(?:\.|,|$)"` | FOOD |
| **Sport** | `@"i (?:play|played) ([\w\s]{2,20}?)(?:\.|,|$| (?:competitively|recreationally|for fun|in a league|on a team))"` | SPORT |
| **Goal** | `@"(?:my goal is|i want to|i'm trying to|i hope to|i dream of|i'd love to) ([\w\s]{3,40}?)(?:\.|,|$)"` | GOAL |
| **Fear** | `@"(?:i(?:'m| am) afraid of|i fear|my biggest fear is) ([\w\s]{2,30}?)(?:\.|,|$)"` | FEAR |
| **Mood** | `@"i(?:'m| am) (?:feeling |really |so |pretty |quite )?(stressed|anxious|depressed|happy|excited|bored|lonely|overwhelmed|burnt out|exhausted|nervous|worried|sad|angry|frustrated|content|grateful|proud|motivated)(?:\b)"` | MOOD |
| **Health** | `@"i(?:'m| am) (?:dealing with|struggling with|managing|living with) ([\w\s]{2,30}?)(?:\.|,|$)"` | HEALTH |
| **Sleep** | `@"i (?:usually |normally |always |typically )?(?:go to (?:sleep|bed)|wake up|sleep) (?:at|around|by) ([\d:apm\s]{3,15}?)(?:\.|,|$)"` | SLEEP |
| **Language** | `@"i speak ([\w\s,and]{2,40}?)(?:\.|$| fluently| natively| as my| at home)"` | LANGUAGE |
| **Living Situation** | Pattern matching for: renting, owns home, lives alone, lives with family, has roommates, lives with partner | LIVING_SITUATION |
| **Nationality** | Nationality matching pattern | NATIONALITY |

---

## Prompt Formatting
Memories are formatted for inclusion in the LLM prompt as follows:
- Lines format: `- KEY: value`
- Maximum 800 characters total
- Most recent memories kept first (file insertion order)
- When trimming, keep as many complete lines as possible from the end of the list

---

## Extraction Trigger
Memory extraction