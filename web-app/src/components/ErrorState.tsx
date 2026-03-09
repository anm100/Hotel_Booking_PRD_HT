interface Props {
  message: string;
}

export function ErrorState({ message }: Props) {
  return <p className="state error">{message}</p>;
}
