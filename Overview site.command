#!/bin/bash
# Double-click me in the Finder: starts the overview site, opens it in the browser and shows a small menu. It goes on running when this window is closed. All about it: Tools/review/README.md
cd "$(dirname "$0")" || exit 1
command -v python3 > /dev/null || { echo "This needs Python 3. Type  xcode-select --install  and start me again."; read -r _; exit 1; }
page=http://127.0.0.1:8321; site() { python3 -I Tools/review/serve.py "$@"; }
echo; site --start --open || { read -r _; exit 1; }
while true; do
  printf '\n  Open a page\n    1  Review: films and pictures, watch and mark\n    2  Perks: names, numbers, ideas\n    3  Session: the work in numbers\n    4  Story: the making of, with pictures\n    5  What it would cost through the API, live in this window\n    6  Guide: how all of this is used\n    7  Now: how it is going, the finished games\n\n    s  Stop the server\n    q  Leave it running and go\n\n  Type one of these and press Return: '
  read -r key || exit 0; echo
  case "$key" in
    1|"") open $page/ ;;
    2) open $page/perks ;;
    3) open $page/session ;;
    4) open $page/story ;;
    5) (python3 -I Tools/cost/cost.py --watch) ;;
    6) open $page/guide ;;
    7) open $page/now ;;
    s|S) site --stop; printf '\n  Return starts it again, q and Return goes: '; read -r key || exit 0; case "$key" in q|Q) exit 0 ;; esac; site --start --open ;;
    q|Q) site --status; printf '\n  You can close this window now. To stop the server later, open me again and type s, or click on Server at the top right of any page.\n\n'; exit 0 ;;
    *) echo "  That is not on the list." ;;
  esac
done
