// Inno Setup 7.1.1. SetupArchitecture=x64 makes {sys} the native system dir.
var LastPreflightFailure: String;

function NativePowerShell(): String;
begin
  Result := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
end;

function ServiceSwitchArgument(): String;
begin
  Result := ' -InnoBootstrap';
  if CommandLineHas('/ALLOWNEKODROPSWITCH') then Result := Result + ' -AllowServiceSwitch';
end;

function RunNativePreflight(const Role, Target: String; Probe: Boolean): Boolean;
var
  Args, Root, Report, Line, ChildScript: String;
  Output: TExecOutput;
  Code, I: Integer;
begin
  Result := False;
  LastPreflightFailure := '';
  Root := ExpandConstant('{param:AURORATEMPROOT|}');
  if not FileExists(NativePowerShell()) then
  begin
    Log('Native PowerShell missing: ' + NativePowerShell());
    Exit;
  end;
  if Role = 'Uninstall' then
    ChildScript := ExpandConstant('{app}\preflight.ps1')
  else
  begin
    ExtractTemporaryFiles('{tmp}\nekodrop-stage\native-tools.ps1');
    ExtractTemporaryFiles('{tmp}\nekodrop-stage\migration-journal.ps1');
    ExtractTemporaryFiles('{tmp}\nekodrop-stage\preflight.ps1');
    ChildScript := ExpandConstant('{tmp}\nekodrop-stage\preflight.ps1');
  end;
  Args := '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' + ChildScript +
    '" -Role ' + Role + ' -Target "' + Target + '"';
  if Role <> 'Uninstall' then
  begin
    Args := Args + ' -SetupTemp "' + ExpandConstant('{tmp}') +
      '" -ExpectedTempRoot "' + Root + '" -SetupPath "' + ExpandConstant('{srcexe}') +
      '" -SetupProcess64 ' + IntToStr(Ord(IsCurrentProcess64Bit));
    if CommandLineHas('/ALLOWNEKODROPSWITCH') then Args := Args + ' -AllowServiceSwitch';
    if Probe then
    begin
      Report := ExpandConstant('{param:AURORAPROBEREPORT|}');
      if Report = '' then Exit;
      Args := Args + ' -Probe -ReportPath "' + Report + '"';
    end
    else if FileExists(ExpandConstant('{tmp}\nekodrop-stage\AuroraSigning.dll')) then
      Args := Args + ' -CheckPayload';
  end;
  Log('Native PowerShell: ' + NativePowerShell());
  Log('Setup process64=' + IntToStr(Ord(IsCurrentProcess64Bit)) + '; actual tmp=' + ExpandConstant('{tmp}'));
  if ExecAndCaptureOutput(NativePowerShell(), Args, '', SW_HIDE, ewWaitUntilTerminated, Code, Output) then
  begin
    for I := 0 to GetArrayLength(Output.StdOut) - 1 do
    begin
      Line := Output.StdOut[I];
      Log('Preflight: ' + Line);
      LastPreflightFailure := LastPreflightFailure + Line + #13#10;
    end;
    for I := 0 to GetArrayLength(Output.StdErr) - 1 do Log('Preflight stderr: ' + Output.StdErr[I]);
    Result := Code = 0;
    if Result then LastPreflightFailure := '';
  end;
end;

function InitializeSetup(): Boolean;
var Root, Actual: String;
begin
  Result := False;
  // Mandatory explicit root: launching the EXE without the elevated launcher
  // cannot silently put its payload under a different user's default Temp.
  Root := AddBackslash(ExpandConstant('{param:AURORATEMPROOT|}'));
  Actual := ExpandConstant('{tmp}');
  if (Root = '\') or (CompareText(Copy(Actual, 1, Length(Root)), Root) <> 0) then
  begin
    Log('Temporary root mismatch: requested=' + Root + '; actual=' + Actual);
    SuppressibleMsgBox('Temporary directory validation failed. Use Start-AuroraDrop-Setup.ps1; it elevates before setting the temporary root. No installation performed.', mbError, MB_OK, IDOK);
    Exit;
  end;
  if CommandLineHas('/AURORAPROBE') then
  begin
    if not RunNativePreflight('Install', ExpandConstant('{param:DIR|{autopf}\AuroraDrop}'), True) then
      Log('AURORA_PROBE_FAILED')
    else Log('AURORA_PROBE_PASSED: exiting before installation initialization');
    Exit; // Always refuse installation in probe mode, even on failure.
  end;
  if CommandLineHas('/AURORACHECKONLY') then
  begin
    if RunNativePreflight('Install', ExpandConstant('{param:DIR|{autopf}\AuroraDrop}'), False) then
      Log('AURORA_CHECK_READY: diagnostics only; installation refused')
    else Log('AURORA_CHECK_BLOCKED: ' + LastPreflightFailure);
    Exit; // Exercise the production preflight, never enter installation.
  end;
  Result := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  Result := '';
  if not RunNativePreflight('Install', ExpandConstant('{app}'), False) then
    Result := 'Preflight failed before system changes: ' + LastPreflightFailure
  else
  begin
    ExtractTemporaryFiles('{tmp}\nekodrop-stage\*');
    if not RunNativePreflight('Install', ExpandConstant('{app}'), False) then
      Result := 'Payload preflight failed before system changes: ' + LastPreflightFailure;
  end;
end;

function InitializeUninstall(): Boolean;
begin
  // Runs before every [UninstallRun] entry, including client --unregister.
  Result := RunNativePreflight('Uninstall', ExpandConstant('{app}'), False);
  if not Result then
    SuppressibleMsgBox('Uninstall preflight failed. Shared lifecycle owner or native tools could not be verified. No uninstall performed.', mbError, MB_OK, IDOK);
end;
