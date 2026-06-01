# Nebula Cards — Concept Document

## Overview

Nebula Cards is a mobile-first flashcard web app designed to help users study for the CCA-F certification. It supports multiple users, each managing their own decks and tracking their own study progress.

---

## Goals

- Improve fullstack development skills
- Refine AI-assisted development skills
- Build a useful CCA-F study tool
- Deploy a live app online

---

## Tech Stack

| Layer    | Technology                    |
|----------|-------------------------------|
| Frontend | React (mobile-first)          |
| Backend  | .NET (C#)                     |
| Database | PostgreSQL (Neon — free tier) |
| Auth     | Microsoft OAuth 2.0 + BFF     |
| Hosting  | Render                        |

---

## Authentication

Microsoft OAuth 2.0 via the BFF (Backend for Frontend) pattern. Supports personal Microsoft accounts (`@outlook.com`, `@hotmail.com`) and work/school accounts (multi-tenant). `Microsoft.Identity.Web` handles the backend OAuth flow.

The .NET backend owns the entire OAuth dance. The React frontend never handles a token — it only holds an `httpOnly` session cookie set by the backend after login.

### BFF Flow
1. User clicks "Login with Microsoft" on React app
2. React calls backend `/auth/login`
3. Backend redirects browser to Microsoft
4. Microsoft redirects back to backend with auth code
5. Backend exchanges code for tokens, stores server-side
6. Backend sets `httpOnly` session cookie on the browser
7. React uses cookie for all subsequent API calls

---

## API Endpoints

```
POST   /api/auth/login                             // Initiate Microsoft OAuth flow
GET    /api/decks                                  // Get user's decks
POST   /api/decks                                  // Create deck (userId from session)
GET    /api/decks/{deckId}                         // Get deck (verify ownership)
GET    /api/decks/{deckId}/cards                   // Get cards for a deck
DELETE /api/decks/{deckId}                         // Delete deck + cascade cards + stats
POST   /api/decks/{deckId}/cards/{cardId}/attempt  // Record study attempt
```

---

## Database Schema

### Users
| Column       | Type     | Notes       |
|--------------|----------|-------------|
| UserId       | PK       |             |
| Email        | string   | unique      |
| CreatedAt    | datetime |             |

### Decks
| Column    | Type     | Notes   |
|-----------|----------|---------|
| DeckId    | PK       |         |
| UserId    | FK       | → Users |
| DeckName  | string   |         |
| CreatedAt | datetime |         |

### Cards
| Column     | Type   | Notes           |
|------------|--------|-----------------|
| CardId     | PK     |                 |
| DeckId     | FK     | → Decks         |
| Front      | string |                 |
| Back       | string |                 |
| Tags       | string | JSON array      |
| Domain     | string | CCA-F exam domain |
| Difficulty | string |                 |

### UserCardStats
| Column       | Type     | Notes                  |
|--------------|----------|------------------------|
| UserId       | FK       | → Users (composite PK) |
| CardId       | FK       | → Cards (composite PK) |
| TimesRight   | int      |                        |
| TimesWrong   | int      |                        |
| LastReviewed | datetime |                        |
| NextReviewAt | datetime | SM-2 next review date  |

### StudySessions
| Column       | Type     | Notes    |
|--------------|----------|----------|
| SessionId    | PK       |          |
| UserId       | FK       | → Users  |
| DeckId       | FK       | → Decks  |
| StartedAt    | datetime |          |
| EndedAt      | datetime | nullable |
| CardsStudied | int      |          |

---

## Deck Upload Format (JSON)

Decks are created by pasting JSON:

```json
{
  "name": "CCA-F Domain 1 — Containers",
  "domain": "Containers",
  "cards": [
    {
      "front": "What is a container image layer?",
      "back": "A read-only layer in a union filesystem that makes up a container image.",
      "tags": ["containers", "images"],
      "difficulty": "medium"
    }
  ]
}
```

---

## Study Mode

Uses **SM-2 spaced repetition**. Cards are surfaced based on `NextReviewAt` — cards you struggle with come back sooner, cards you know well are delayed. Each session ends with a summary screen showing cards right, cards wrong, and time spent.

Reference: [Algorithm SM-2 — SuperMemo Guru](https://www.supermemo.guru/wiki/Algorithm_SM-2)

---

## Frontend Screens

### MVP
| Screen         | Notes                        |
|----------------|------------------------------|
| Login          | "Sign in with Microsoft"     |
| User Dashboard | List user's decks            |
| Upload Deck    | Paste JSON                   |
| Study Screen   | Flip cards, mark right/wrong |
| Session Summary| Cards right/wrong, time spent|
| Deck Stats     | Progress view per deck       |

### Post-MVP
| Screen                 | Notes                   |
|------------------------|-------------------------|
| User Stats Dashboard   | Across all decks        |
| Card History           |                         |
| Difficulty Filtering   |                         |
| Tag / Domain Filtering |                         |
| Profile / Preferences  |                         |

---

## Frontend Architecture

- **React Query (TanStack Query)** — server state (decks, cards, stats)
- **Zustand** — client state (auth, active study session)
- **React Router** — routing

---

## Deployment

- **Render** — backend hosting (free tier, spins down after 15 min inactivity, ~30s cold start)
- **Neon** — PostgreSQL (free tier, no inactivity deletion)
