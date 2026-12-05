// Inno Setup 7.1.1. SetupArchitecture=x64 makes {sys} the native system dir.
var
  LastPreflightFailure: String;
  MigrationConsent, TapRepairConsent: Boolean;
  BootstrapExitCode: Integer;

function NativePowerShell(): String;
begin
  Result := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
end;

function ServiceSwitchArgument(): String;
begin
  Result := ' -InnoBootstrap';
  if CommandLineHas('/ALLOWNEKODROPSWITCH') or MigrationConsent then Result := Result + ' -AllowServiceSwitch';
  if CommandLineHas('/ALLOWTAPREPAIR') or TapRepairConsent then Result := Result + ' -AllowTapRepair';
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
    ExtractTemporaryFiles('{tmp}\nekodrop-stage\offline-tap.ps1');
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
    if CommandLineHas('/ALLOWNEKODROPSWITCH') or MigrationConsent then Args := Args + ' -AllowServiceSwitch';
    if CommandLineHas('/ALLOWTAPREPAIR') or TapRepairConsent then Args := Args + ' -AllowTapRepair';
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
var Root, Actual, Args, ArgumentFile: String;
    Forwarded: TArrayOfString;
    I: Integer;
begin
  Result := False;
  // Single EXE entry: restart under a newly secured TEMP before extraction.
  if ExpandConstant('{param:AURORATEMPROOT|}') = '' then
  begin
    ExtractTemporaryFiles('{tmp}\nekodrop-stage\bootstrap-offline.ps1');
    ArgumentFile := ExpandConstant('{tmp}\forwarded-arguments.txt');
    SetArrayLength(Forwarded, ParamCount);
    for I := 1 to ParamCount do Forwarded[I-1] := ParamStr(I);
    if not SaveStringsToUTF8File(ArgumentFile, Forwarded, False) then Exit;
    Args := '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' +
      ExpandConstant('{tmp}\nekodrop-stage\bootstrap-offline.ps1') +
      '" -Setup "' + ExpandConstant('{srcexe}') + '" -ArgumentsFile "' + ArgumentFile + '"';
    if not Exec(NativePowerShell(), Args, '', SW_HIDE, ewWaitUntilTerminated, BootstrapExitCode) then BootstrapExitCode := 1;
    Exit;
  end;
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
var Attempt: Integer;
    Consented: Boolean;
begin
  Result := '';
  for Attempt := 0 to 1 do
  begin
    if RunNativePreflight('Install', ExpandConstant('{app}'), False) then Break;
    Consented := False;
    if (Pos('Shared NekoDropService belongs to', LastPreflightFailure) > 0) and not WizardSilent then
      if SuppressibleMsgBox('已有 NekoDrop 共享服务。是否授权迁移？原目录保留，并建立恢复记录。' + #13#10 +
        'Migrate the existing NekoDrop shared service with a recovery journal?', mbConfirmation, MB_YESNO, IDNO) = IDYES then begin MigrationConsent := True; Consented := True; end;
    if (Pos('TAP_REPAIR_CONSENT_REQUIRED', LastPreflightFailure) > 0) and not WizardSilent then
      if SuppressibleMsgBox('共享 TAP 驱动需要升级，可能影响其他 VPN。请先关闭 VPN。是否授权内置依赖离线修复？' + #13#10 +
        'Shared TAP upgrade required. Close other VPNs. Allow offline repair?', mbConfirmation, MB_YESNO, IDNO) = IDYES then begin TapRepairConsent := True; Consented := True; end;
    if not Consented then Break;
  end;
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
