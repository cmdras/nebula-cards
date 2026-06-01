# Nebula Cards — Design Pitch

## What is it?

A mobile-first flashcard web app for studying and preparing for exams. Users log in, manage their own decks of flashcards, and study them with spaced repetition.

---

## Pages (MVP)

### 1. Login
- Single call-to-action: "Sign in with Microsoft"
- No other inputs or forms

### 2. User Dashboard
- Lists the user's decks
- Entry point to upload a new deck or start studying an existing one

### 3. Upload Deck
- A single large text area for pasting JSON
- A submit button

### 4. Study Screen
- Shows one card at a time (front side)
- A way to flip the card to reveal the back
- After flipping: two buttons — "Got it" / "Missed it"
- Repeat until session ends

### 5. Session Summary
- Shown after a study session ends
- Displays: cards answered correctly, cards answered incorrectly, time spent

### 6. Deck Stats
- Progress view for a single deck
- Shows how the user is doing on that deck over time

---

## Pages (Post-MVP)

| Page | Purpose |
|------|---------|
| User Stats Dashboard | Progress across all decks |
| Card History | Review past attempts per card |
| Difficulty Filtering | Filter cards by difficulty |
| Tag / Domain Filtering | Filter cards by tag or exam domain |
| Profile / Preferences | User settings |
