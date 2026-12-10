#!/usr/bin/env sh
# Safe one-command start for trainees. Clears leftover MyKids containers first
# so a previous attempt cannot block this run.
set -e
cd "$(dirname "$0")"

if [ ! -f .env ]; then
  cp .env.example .env
  echo "Created .env from .env.example"
fi

docker compose down --remove-orphans >/dev/null 2>&1 || true
# Older compose files used fixed names; remove them if they still exist.
docker rm -f mykids-sqlserver mykids-api >/dev/null 2>&1 || true

exec docker compose up --build "$@"
