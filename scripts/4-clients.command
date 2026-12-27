#!/bin/zsh
set -eu

folder="${0:A:h}"
app="$folder/DotAndGame.app"
build="$folder/../DotAndGame.App/bin/Release/net10.0-maccatalyst"
arch=$(uname -m)
if [[ "$arch" == x86_64 ]]; then
    arch=x64
fi
if [[ ! -d "$app" ]]; then
    # При универсальной сборке папка конкретной архитектуры может быть промежуточной.
    app="$build/DotAndGame.app"
    native="$build/maccatalyst-$arch/DotAndGame.app"
    if [[ ! -d "$app" || "$native/Contents/MacOS/DotAndGame.App" -nt "$app/Contents/MacOS/DotAndGame.App" ]]; then
        app="$native"
    fi
fi
if [[ ! -d "$app" ]]; then
    print -u2 'Поместите 4-clients.command рядом с обновлённым DotAndGame.app.'
    exit 1
fi

table=$(uuidgen)
launch_args=("--local-table=$table")
if [[ ${1:-} == --verify ]]; then
    report="$HOME/Library/Containers/club.dotandgame.midnight/Data/Library/Caches/verify-$table"
    launch_args+=(--verify "--report=$report")
    print 'Проверяю раздачу в четырёх окнах…'
else
    print 'Открываю четыре окна. В окне «Игрок 1» дождитесь всех участников и нажмите «Начать игру».'
fi
for seat in 2 3 4; do
    open -n -g "$app" --args "${launch_args[@]}" "--seat=$seat"
done
open -n "$app" --args "${launch_args[@]}" --seat=1

if [[ ${1:-} == --verify ]]; then
    for attempt in {1..90}; do
        errors=("$report"/*.error(N))
        if (( ${#errors} )); then
            cat "${errors[@]}" >&2
            exit 1
        fi
        files=("$report"/*.txt(N))
        if (( ${#files} == 4 )); then
            awk '{print}' "${files[@]}"
            awk '
                !/^seat=[0-3] revision=[0-9]+ turn=-?[0-9]+ cards=5 players=4$/ { bad=1 }
                seen[$1]++ { bad=1 }
                NR==1 { revision=$2; turn=$3 }
                $2!=revision || $3!=turn { bad=1 }
                END { exit (bad || NR!=4) }
            ' "${files[@]}"
            print 'Все четыре места получили одну ревизию и по пять карт.'
            exit 0
        fi
        sleep 1
    done
    print -u2 "Нет отчёта от всех окон. Проверьте $report"
    exit 1
fi
