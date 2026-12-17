@{
    # Errors fail CI. Warnings are printed for review.
    Severity     = @('Error', 'Warning')
    ExcludeRules = @(
        # The toolbox and packaging scripts are interactive console tools by design.
        'PSAvoidUsingWriteHost',
        # Short internal helper names (Log, Set-Dword) read better in a single-file script.
        'PSUseApprovedVerbs',
        'PSUseShouldProcessForStateChangingFunctions',
        'PSUseSingularNouns'
    )
}
