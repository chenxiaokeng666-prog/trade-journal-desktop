# Local quality gate. Everything here runs on Linux, macOS and Windows (Git Bash);
# the WPF project itself is built and screenshotted by CI on windows-latest.
SLNF := TradeJournal.Linux.slnf
DOTNET ?= dotnet

.PHONY: restore format lint build test coverage preview verify clean

restore:
	$(DOTNET) tool restore
	$(DOTNET) restore $(SLNF)

format:
	$(DOTNET) format $(SLNF) --severity warn

lint: restore
	$(DOTNET) format $(SLNF) --verify-no-changes --no-restore --severity warn

build: restore
	$(DOTNET) build $(SLNF) --no-restore -c Release

test: build
	$(DOTNET) test $(SLNF) --no-build -c Release

coverage: build
	rm -rf TestResults coverage
	$(DOTNET) test $(SLNF) --no-build -c Release --collect "XPlat Code Coverage" --results-directory TestResults
	$(DOTNET) reportgenerator -reports:"TestResults/**/coverage.cobertura.xml" -targetdir:coverage -reporttypes:"TextSummary;Html" -assemblyfilters:"-TradeJournal.Preview" -classfilters:"-TradeJournal.Data.Migrations.*"
	@sed -n '1,20p' coverage/Summary.txt

preview: build
	$(DOTNET) run --project tools/TradeJournal.Preview -c Release --no-build -- docs/media

verify: lint coverage preview
	@echo "verify: format, build (warnings as errors), tests with coverage and the core preview all passed"

clean:
	rm -rf TestResults coverage
	$(DOTNET) clean $(SLNF)
