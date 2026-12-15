// Inno Setup 7.1.1. SetupArchitecture=x64 makes {sys} the native system dir.
var
  LastPreflightFailure: String;
  MigrationConsent, TapRepairConsent, SigningConsent: Boolean;
  BootstrapExitCode: Integer;

function NativePowerShell(): String;
begin
  Result := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
end;

function ServiceSwitchArgument(): String;
begin
  Result := ' -InnoBootstrap';
  if SigningConsent then Result := Result + ' -AllowLocalSigning';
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
  // Upstream Inno Setup owns elevation, extraction and the interactive wizard.
  // The old external launcher remains optional; no self-relaunch is required.
  Root := AddBackslash(ExpandConstant('{param:AURORATEMPROOT|}'));
  Actual := ExpandConstant('{tmp}');
  if (Root <> '\') and (CompareText(Copy(Actual, 1, Length(Root)), Root) <> 0) then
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

// Resolve legacy layouts on the directory page, before Windows trust consent.
function NextButtonClick(CurPageID: Integer): Boolean;
var
  Candidate, Old: String;
begin
  Result := True;
  if (CurPageID <> wpSelectDir) or WizardSilent then Exit;
  Old := WizardDirValue;
  if not DirExists(Old) then Exit;
  if RunNativePreflight('Install', Old, False) then Exit;
  if Pos('AURORA_NEW_DIRECTORY_REQUIRED', LastPreflightFailure) = 0 then Exit;
  Result := False;
  Candidate := Old + '-1.1.0';
  if DirExists(Candidate) or FileExists(Candidate) then
  begin
    MsgBox('请保留原目录，另选空目录。 / Keep the existing folder and choose a new empty directory.', mbInformation, MB_OK);
    Exit;
  end;
  if MsgBox('检测到旧版登录助手或服务记录异常。保留原目录，改用以下新目录？请再次点击下一步确认。' + #13#10 +
    'The old folder contains a retired helper or has inconsistent service state. Keep it intact and select this new folder? Review it and click Next again. Service migration requires separate consent.' + #13#10 +
    Candidate, mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
    WizardForm.DirEdit.Text := Candidate;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var Attempt: Integer;
    Consented: Boolean;
begin
  Result := '';
  if not SigningConsent then
  begin
    Result := 'Local certificate trust requires explicit consent. / 需要明确授权本机证书信任。';
    if WizardSilent then Exit;
    if MsgBox('AuroraDrop 内部工程包。仅限获批的隔离测试环境。是否授权将本机自签证书加入本机受信任根及受信任发布者，用于驱动和资源管理器扩展？' + #13#10 +
      'Internal engineering build for authorized test systems only. Trust a local signing certificate in Local Machine Root and Trusted Publishers for the driver and Explorer extension?',
      mbConfirmation, MB_YESNO or MB_DEFBUTTON2) <> IDYES then Exit;
    SigningConsent := True;
    Result := '';
  end;
  for Attempt := 0 to 1 do
  begin
    if RunNativePreflight('Install', ExpandConstant('{app}'), False) then Break;
    Consented := False;
    if (Pos('PREFLIGHT FAILED: Shared NekoDropService belongs to', LastPreflightFailure) > 0) and not WizardSilent then
      if SuppressibleMsgBox('已有 NekoDrop 共享服务。是否授权迁移？原目录保留，并建立恢复记录。' + #13#10 +
        'Migrate this verified service with a recovery journal?' + #13#10 + LastPreflightFailure, mbConfirmation, MB_YESNO, IDNO) = IDYES then begin MigrationConsent := True; Consented := True; end;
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
