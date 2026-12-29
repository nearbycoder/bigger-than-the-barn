#!/bin/bash
# models/folk/go.sh [names]: build in the background with a log, so a slow machine does not stop the work
# SPP and RES are low so a busy machine still answers
cd "$(dirname "$0")/../.."; (date; SPP=10 LINES_=60 models/build.sh folk "$@"; date; echo DONE) > build/logs/folk.log 2>&1
