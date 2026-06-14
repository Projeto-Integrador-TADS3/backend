#!/usr/bin/env bash
set -euo pipefail

# Uso: ./setup-s3.sh <bucket-name> [region] [--create-iam]
#
# Por padrão NÃO cria IAM user (modo Learner Lab — a role voclabs não tem
# permissões IAM). Use as credenciais do próprio lab (AWS Academy → AWS Details
# → AWS CLI). Para ambientes com permissões IAM completas, passe --create-iam.

BUCKET=""
REGION="us-east-1"
CREATE_IAM=false

while [[ $# -gt 0 ]]; do
  case "$1" in
    --create-iam) CREATE_IAM=true; shift ;;
    -*) echo "Unknown flag: $1" >&2; exit 1 ;;
    *)
      if [[ -z "$BUCKET" ]]; then BUCKET="$1"
      elif [[ "$REGION" == "us-east-1" ]]; then REGION="$1"
      else echo "Unexpected arg: $1" >&2; exit 1
      fi
      shift
      ;;
  esac
done

if [[ -z "$BUCKET" ]]; then
  echo "Usage: $0 <bucket-name> [region] [--create-iam]" >&2
  exit 1
fi

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "==> Creating bucket '$BUCKET' in '$REGION'..."
CREATE_ARGS=(--bucket "$BUCKET" --region "$REGION")
if [[ "$REGION" != "us-east-1" ]]; then
  CREATE_ARGS+=(--create-bucket-configuration "LocationConstraint=$REGION")
fi
aws s3api create-bucket "${CREATE_ARGS[@]}" || echo "(bucket may already exist)"

echo "==> Blocking all public access..."
aws s3api put-public-access-block --bucket "$BUCKET" --public-access-block-configuration \
  "BlockPublicAcls=true,IgnorePublicAcls=true,BlockPublicPolicy=true,RestrictPublicBuckets=true"

echo "==> Applying lifecycle rules..."
aws s3api put-bucket-lifecycle-configuration \
  --bucket "$BUCKET" \
  --lifecycle-configuration "file://$SCRIPT_DIR/s3-lifecycle.json"

if [[ "$CREATE_IAM" == "true" ]]; then
  echo "==> Creating IAM user 'pi-backend-s3'..."
  aws iam create-user --user-name pi-backend-s3 || echo "(user may already exist)"

  POLICY=$(sed "s|<BUCKET_NAME>|$BUCKET|g" "$SCRIPT_DIR/s3-policy.json")
  aws iam put-user-policy \
    --user-name pi-backend-s3 \
    --policy-name "S3Access_$BUCKET" \
    --policy-document "$POLICY"

  echo "==> Creating access key (save these — secret shown once)..."
  aws iam create-access-key --user-name pi-backend-s3 \
    --query 'AccessKey.[AccessKeyId,SecretAccessKey]' \
    --output text

  echo ""
  echo "==> Done. Add the credentials above to your environment:"
  echo "AWS_ACCESS_KEY_ID=<id>"
  echo "AWS_SECRET_ACCESS_KEY=<secret>"
  echo "Aws__BucketName=$BUCKET"
  echo "Aws__Region=$REGION"
else
  echo ""
  echo "==> Done (Learner Lab mode — IAM skipped)."
  echo "Using credentials from ~/.aws/credentials or env vars."
  echo ""
  echo "Run the backend with:"
  echo "  export AWS_REGION=$REGION"
  echo "  export Aws__BucketName=$BUCKET"
  echo "  dotnet run"
  echo ""
  echo "For environments with full IAM access, re-run with --create-iam."
fi
