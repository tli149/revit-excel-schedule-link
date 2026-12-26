using System;
using Autodesk.Revit.DB;
using ExcelScheduleLink.Contracts;

namespace ExcelScheduleLink.Revit2024.Link
{
    internal sealed class ModelMutationFailure
    {
        public string Message { get; private set; }
        public bool FatalRegeneration { get; private set; }
        public bool TransactionStarted { get; private set; }
        public bool RollbackVerified { get; private set; }
        public ScheduleIntegrityFlowDecisions.ReloadFailureTransactionObservation
            Observation { get; private set; }

        internal static ModelMutationFailure Describe<T>(
            ModelMutationResult<T> result,
            ModelMutationOperation operation,
            string scheduleName = null,
            string failureHeader = null)
        {
            if (result == null)
            {
                throw new ArgumentNullException("result");
            }
            if (result.Status == ModelMutationStatus.Committed)
            {
                throw new ArgumentException(
                    "A committed mutation cannot be described as a failure.", "result");
            }

            bool transactionStarted = result.TransactionStarted;
            bool rollbackVerified = transactionStarted && result.RollbackVerified;
            ScheduleIntegrityFlowDecisions.ReloadFailureTransactionObservation observation =
                result.Status == ModelMutationStatus.NotStarted
                    ? ObserveReloadFailure(false, result.StartStatus)
                    : ObserveReloadFailure(result.TransactionStarted, result.RollbackStatus);

            string message;
            bool fatalRegeneration = result.Status == ModelMutationStatus.FatalRegeneration;
            if (fatalRegeneration)
            {
                message = UserMessages.RegenerationFailure;
            }
            else if (result.Status == ModelMutationStatus.NotStarted)
            {
                string status = result.StartStatus.HasValue
                    ? result.StartStatus.Value.ToString() : string.Empty;
                if (ScheduleIntegrityFlowDecisions.MayQueryOwnershipAfterReloadFailure(
                    observation))
                {
                    message = UserMessages.MutationStartFailure(
                        operation, status, null, true);
                }
                else
                {
                    message = UserMessages.MutationStartFailure(
                        operation, status, null, false);
                }
            }
            else if (result.Status == ModelMutationStatus.StartThrew)
            {
                string cause = result.Exception == null
                    ? string.Empty : result.Exception.Message;
                if (ScheduleIntegrityFlowDecisions.MayQueryOwnershipAfterReloadFailure(
                    observation))
                {
                    message = UserMessages.MutationStartFailure(
                        operation, string.Empty, cause, true);
                }
                else
                {
                    message = UserMessages.MutationStartFailure(
                        operation, string.Empty, cause, false);
                }
            }
            else if (result.Status == ModelMutationStatus.Aborted)
            {
                message = UserMessages.MutationRolledBackFailure(
                    operation, result.AbortReason, rollbackVerified, failureHeader);
            }
            else if (result.Status == ModelMutationStatus.CommitNotCommitted)
            {
                string status = result.CommitStatus.HasValue
                    ? result.CommitStatus.Value.ToString() : string.Empty;
                message = UserMessages.MutationCommitNotCompleted(
                    operation, status, rollbackVerified, failureHeader);
            }
            else if (result.Status == ModelMutationStatus.Failed
                && result.Exception is UnsafeScheduleStyleException)
            {
                message = UserMessages.MutationUnsafeStyles(
                    operation, scheduleName, rollbackVerified);
            }
            else
            {
                string cause = result.Exception == null
                    ? string.Empty : result.Exception.Message;
                message = UserMessages.MutationRolledBackFailure(
                    operation, cause, rollbackVerified, failureHeader);
            }

            return new ModelMutationFailure
            {
                Message = message ?? string.Empty,
                FatalRegeneration = fatalRegeneration,
                TransactionStarted = transactionStarted,
                RollbackVerified = rollbackVerified,
                Observation = observation
            };
        }

        private static ScheduleIntegrityFlowDecisions.ReloadFailureTransactionObservation
            ObserveReloadFailure(bool transactionStarted, TransactionStatus? status)
        {
            if (!status.HasValue)
            {
                return ScheduleIntegrityFlowDecisions
                    .ReloadFailureTransactionObservation.Unreadable;
            }
            switch (status.Value)
            {
                case TransactionStatus.Pending:
                    return ScheduleIntegrityFlowDecisions
                        .ReloadFailureTransactionObservation.Pending;
                case TransactionStatus.Committed:
                    return ScheduleIntegrityFlowDecisions
                        .ReloadFailureTransactionObservation.Committed;
                case TransactionStatus.RolledBack:
                    return ScheduleIntegrityFlowDecisions
                        .ReloadFailureTransactionObservation.RolledBack;
                case TransactionStatus.Uninitialized:
                    return transactionStarted
                        ? ScheduleIntegrityFlowDecisions
                            .ReloadFailureTransactionObservation.Unreadable
                        : ScheduleIntegrityFlowDecisions
                            .ReloadFailureTransactionObservation.NotStarted;
                default:
                    return ScheduleIntegrityFlowDecisions
                        .ReloadFailureTransactionObservation.Unreadable;
            }
        }
    }
}
